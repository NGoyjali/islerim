using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using TodoApp.Data;
using TodoApp.Languages;

namespace TodoApp.ViewModels;

public partial class MainViewModel
{
    private int _toastNumber;

    [ObservableProperty]
    public partial ToastViewModel? Toast { get; private set; }

    private IEnumerable<TaskBoard> Boards => [Open, Done, Today];

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task AddItemAsync()
    {
        if (SelectedProject is not { } project || !Draft.CanSave)
            return;

        var draft = Draft;
        Draft = new TaskDraft();
        try
        {
            await AddTaskAsync(project, draft);
        }
        catch
        {
            if (SelectedProject == project)
                Draft = draft;
            throw;
        }
    }

    public async Task AddTaskAsync(ProjectViewModel project, TaskDraft draft)
    {
        var item = await _store.AddItemAsync(project.Id, draft.ToNewTask());
        project.OpenCount++;
        await RefreshTodayCountAsync();
        if (ShowWeek)
            await ReloadWeekAsync();
        if (Boards.Any(b => b.Items.Any(i => i.Id == item.Id)))
            return;

        var task = new TaskViewModel(item, project);
        if (ShowProject && SelectedProject == project)
        {
            ShowDone = false;
            if (!Filter.Matches(task))
                Filter.Clear();
        }
        AddToBoard(task)?.Reveal(task);
    }

    private TaskBoard? AddToBoard(TaskViewModel item)
    {
        var board =
            Page == Page.Today ? IsForToday(item) ? Today : null
            : Page == Page.Project && SelectedProject == item.Project ? item.IsDone ? Done : Open
            : null;
        board?.Add(item);
        return board;
    }

    private static bool IsForToday(TaskViewModel item) => !item.IsDone && item.DueAt?.Date <= DateTime.Today;

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task CompleteAsync(TaskViewModel item)
    {
        if (item.IsDone)
            return;

        var completedAt = DateTime.Now;
        item.CompletedAt = completedAt;
        item.Project.OpenCount--;
        item.Project.DoneCount++;
        item.IsExpanded = false;
        Today.Remove(item);
        if (Open.Remove(item))
            Done.Add(item);

        var save = _store.CompleteAsync(item.Id, completedAt);
        await SaveOrReloadAsync(save);
        if (await save is { DueAt: { } nextDue } next)
        {
            item.ClearRecurrence();
            item.Project.OpenCount++;
            AddToBoard(new TaskViewModel(next, item.Project));
            ShowToast(new ToastViewModel(Texts.Format("task.next", DueText.Format(nextDue, next.DueHasTime))));
        }
        await RefreshTodayCountAsync();
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ReopenAsync(TaskViewModel item)
    {
        if (!item.IsDone)
            return;

        item.CompletedAt = null;
        item.Project.DoneCount--;
        item.Project.OpenCount++;
        item.IsExpanded = false;
        if (Done.Remove(item))
            Open.Add(item);
        await SaveOrReloadAsync(_store.ReopenAsync(item.Id));
        await RefreshTodayCountAsync();
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ToggleImportantAsync(TaskViewModel item)
    {
        item.IsImportant = !item.IsImportant;
        SyncBoards();
        await SaveOrReloadAsync(_store.SetImportantAsync(item.Id, item.IsImportant));
    }

    [RelayCommand]
    private void EditItem(TaskViewModel item) => Dialog = new DialogViewModel
    {
        Kind = DialogKind.Task,
        Heading = Texts.Get("task.editTitle"),
        ConfirmText = Texts.Get("dialog.save"),
        Draft = TaskDraft.From(item),
        OnConfirm = async draft =>
        {
            var data = draft.ToData();
            await _store.UpdateItemAsync(item.Id, data);
            item.Apply(data);
            if (!IsForToday(item))
                Today.Remove(item);
            SyncBoards();
            await RefreshTodayCountAsync();
        }
    };

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task DeleteItemAsync(TaskViewModel item)
    {
        await _store.DeleteItemAsync(item.Id);
        Array.ForEach(Boards.ToArray(), b => b.Remove(item));
        SearchResults.Remove(item);
        ChangeCount(item, -1);
        ShowToast(new ToastViewModel(Texts.Format("task.deleted", item.Title), item));
        await RefreshTodayCountAsync();
    }

    [RelayCommand]
    private async Task UndoDeleteAsync()
    {
        if (Toast?.Deleted is not { } item)
            return;

        _toastNumber++;
        Toast = null;
        await _store.RestoreItemAsync(item.Id);
        ChangeCount(item, 1);
        if (IsSearching)
            SearchResults.Insert(0, item);
        else
            AddToBoard(item);
        await RefreshTodayCountAsync();
    }

    private static void ChangeCount(TaskViewModel item, int change)
    {
        if (item.IsDone)
            item.Project.DoneCount += change;
        else
            item.Project.OpenCount += change;
    }

    private async void ShowToast(ToastViewModel toast)
    {
        var number = ++_toastNumber;
        var replaced = Toast?.Deleted;
        Toast = toast;
        if (replaced != null)
            await _store.PurgeItemAsync(replaced.Id);

        await Task.Delay(TimeSpan.FromSeconds(7));
        if (number != _toastNumber)
            return;

        Toast = null;
        if (toast.Deleted != null)
            await _store.PurgeItemAsync(toast.Deleted.Id);
    }

    [RelayCommand]
    private async Task AddStepAsync(TaskViewModel item)
    {
        var title = item.NewStep.Trim();
        if (title.Length == 0)
            return;

        item.NewStep = "";
        var step = await _store.AddStepAsync(item.Id, title);
        AnnounceResize();
        item.Steps.Add(new StepViewModel(step, item));
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ToggleStepAsync(StepViewModel step)
    {
        step.IsDone = !step.IsDone;
        step.Task.RefreshSteps();
        await SaveOrReloadAsync(_store.SetStepDoneAsync(step.Id, step.IsDone));
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task DeleteStepAsync(StepViewModel step)
    {
        AnnounceResize();
        step.Task.Steps.Remove(step);
        await SaveOrReloadAsync(_store.DeleteStepAsync(step.Id));
    }

    [RelayCommand]
    private async Task AddFilesAsync(TaskViewModel item)
    {
        var picker = new OpenFileDialog { Title = Texts.Get("file.pick"), Multiselect = true };
        if (picker.ShowDialog() == true)
            await AttachAsync(item, picker.FileNames);
    }

    public async Task AttachAsync(TaskViewModel item, IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            if (new FileInfo(path).Length > FileStore.MaxSize)
            {
                ShowInfo(Texts.Get("file.tooBig"), Texts.Format("file.tooBigMessage", Path.GetFileName(path)));
                continue;
            }
            AddFile(item, await _store.AddFileAsync(item.Id, path));
        }
    }

    [RelayCommand]
    private async Task PasteImageAsync(TaskViewModel item)
    {
        if (!Clipboard.ContainsImage() || Clipboard.GetImage() is not { } image)
        {
            ShowInfo(Texts.Get("file.noImage"), Texts.Get("file.noImageMessage"));
            return;
        }

        using var content = new MemoryStream();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        encoder.Save(content);
        var name = string.Join(" ", Texts.Get("file.imageName").Split(Path.GetInvalidFileNameChars()));
        AddFile(item, await _store.AddFileAsync(item.Id, $"{name} {DateTime.Now:yyyy-MM-dd HH-mm-ss}.png", content.ToArray()));
    }

    private void AddFile(TaskViewModel item, TaskFile file)
    {
        AnnounceResize();
        item.Files.Add(new FileViewModel(file, item));
    }

    [RelayCommand]
    private void OpenFile(FileViewModel file)
    {
        var path = FileStore.PathOf(file.File);
        if (!File.Exists(path))
        {
            ShowInfo(Texts.Get("file.missing"), Texts.Format("file.missingMessage", file.Name));
            return;
        }

        try
        {
            using var process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (System.ComponentModel.Win32Exception)
        {
            ShowInfo(Texts.Get("file.notOpened"), Texts.Format("file.notOpenedMessage", file.Name));
        }
    }

    [RelayCommand]
    private void DeleteFile(FileViewModel file) => Dialog = new DialogViewModel
    {
        Kind = DialogKind.Danger,
        Heading = Texts.Get("file.deleteTitle"),
        Message = Texts.Format("file.deleteMessage", file.Name),
        ConfirmText = Texts.Get("file.deleteButton"),
        OnConfirm = async _ =>
        {
            await _store.DeleteFileAsync(file.File);
            AnnounceResize();
            file.Task.Files.Remove(file);
        }
    };

    private void ShowInfo(string heading, string message) =>
        Dialog = new DialogViewModel { Kind = DialogKind.Info, Heading = heading, Message = message };

    public async Task CompleteByIdAsync(int id)
    {
        var item = SearchResults.Concat(Boards.SelectMany(b => b.Items)).FirstOrDefault(i => i.Id == id);
        if (item == null && await _store.FindItemAsync(id) is { } stored
            && Projects.FirstOrDefault(p => p.Id == stored.ProjectId) is { } project)
            item = new TaskViewModel(stored, project);
        if (item != null)
            await CompleteAsync(item);
        if (ShowWeek)
            await ReloadWeekAsync();
    }

    public Task SnoozeAsync(int id, int minutes) => _store.SnoozeAsync(id, TimeSpan.FromMinutes(minutes));

    public Task SnoozeUntilTomorrowAsync(int id) => _store.SnoozeUntilAsync(id, DateTime.Today.AddDays(1).AddHours(9));

    public async Task SaveOrderAsync()
    {
        if (SelectedProject is not { } project)
            return;

        await SaveOrReloadAsync(_store.SaveOrderAsync(project.Id, Open.CommitRowOrder()));
    }

    [RelayCommand]
    private void ToggleItem(TaskViewModel item)
    {
        AnnounceResize();
        item.IsExpanded = !item.IsExpanded;
    }

    private void AnnounceResize()
    {
        foreach (var board in Boards)
            board.Rows.AnnounceResize();
    }

    private void SyncBoards()
    {
        foreach (var board in Boards)
            board.Sync();
    }

    private async Task SaveOrReloadAsync(Task save)
    {
        try
        {
            await save;
        }
        catch
        {
            Search = "";
            await LoadProjectsAsync();
            throw;
        }
    }
}
