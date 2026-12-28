using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using TodoApp.Data;

namespace TodoApp.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private const string BackupFilter = "İşlərim nüsxəsi (*.json)|*.json";
    private readonly TodoStore _store;
    private int _searchVersion;
    private int? _loadedProjectId;
    private int? _revealId;

    public MainViewModel(TodoStore store)
    {
        _store = store;
        Open = new TaskBoard(false, Filter);
        Done = new TaskBoard(true, Filter);
    }

    public ObservableCollection<ProjectViewModel> Projects { get; } = [];
    public UpdateViewModel? Update { get; set; }

    public bool IsIdle =>
        Dialog == null && string.IsNullOrWhiteSpace(Draft.Title) && string.IsNullOrWhiteSpace(Draft.Description);

    public TaskFilter Filter { get; } = new();
    public TaskBoard Open { get; }
    public TaskBoard Done { get; }
    public ObservableCollection<TaskViewModel> SearchResults { get; } = [];

    [ObservableProperty]
    public partial bool IsLoaded { get; set; }

    [ObservableProperty]
    public partial ProjectViewModel? SelectedProject { get; set; }

    [ObservableProperty]
    public partial bool ShowDone { get; set; }

    [ObservableProperty]
    public partial TaskDraft Draft { get; set; } = new();

    [ObservableProperty]
    public partial string Search { get; set; } = "";

    [ObservableProperty]
    public partial bool IsSearching { get; set; }

    [ObservableProperty]
    public partial string SearchSummary { get; set; } = "";

    [ObservableProperty]
    public partial DialogViewModel? Dialog { get; set; }

    public async Task LoadAsync()
    {
        await _store.InitializeAsync();
        await LoadProjectsAsync(null);
        IsLoaded = true;
    }

    public void OpenProject(int projectId)
    {
        Search = "";
        SelectedProject = Projects.FirstOrDefault(p => p.Id == projectId) ?? SelectedProject;
        ShowDone = false;
    }

    public void RefreshDue()
    {
        Open.RefreshDue();
        Done.RefreshDue();
        foreach (var item in SearchResults)
            item.RefreshDue();
    }

    private async Task LoadProjectsAsync(int? selectedId)
    {
        var summaries = await _store.GetProjectsAsync();
        Projects.Clear();
        foreach (var summary in summaries)
            Projects.Add(new ProjectViewModel(summary.Project, summary.OpenCount, summary.DoneCount));
        SelectedProject = Projects.FirstOrDefault(p => p.Id == selectedId) ?? Projects.FirstOrDefault();
    }

    async partial void OnSelectedProjectChanged(ProjectViewModel? value)
    {
        ShowDone = false;
        Filter.Clear();
        Draft = new TaskDraft();
        if (IsSearching)
            Search = "";
        else
            await ReloadItemsAsync(value);
    }

    async partial void OnSearchChanged(string value)
    {
        var version = ++_searchVersion;
        var words = SearchText.ToWords(value);
        var wasSearching = IsSearching;
        IsSearching = words.Length > 0;
        if (!IsSearching)
        {
            SearchResults.Clear();
            SearchSummary = "";
            if (wasSearching)
                await ReloadItemsAsync(SelectedProject);
            return;
        }

        await Task.Delay(120);
        if (version != _searchVersion)
            return;

        var items = await _store.GetAllItemsAsync();
        if (version != _searchVersion)
            return;

        var projects = Projects.ToDictionary(p => p.Id);
        var found = items
            .Where(i => projects.ContainsKey(i.ProjectId) && SearchText.Matches($"{i.Title}\n{i.Description}", words))
            .OrderBy(i => i.CompletedAt != null)
            .ThenByDescending(i => i.IsImportant)
            .ThenBy(i => i.ProjectId)
            .ThenBy(i => i.SortOrder)
            .ThenByDescending(i => i.Id)
            .ToList();

        SearchResults.Clear();
        foreach (var item in found)
            SearchResults.Add(new TaskViewModel(item, projects[item.ProjectId]));
        SearchSummary = found.Count == 0 ? "Heç nə tapılmadı. Başqa söz yazın." : $"{found.Count} iş tapıldı";
    }

    private async Task ReloadItemsAsync(ProjectViewModel? project)
    {
        Open.Clear();
        Done.Clear();
        if (project == null)
            return;

        var items = await _store.GetItemsAsync(project.Id);
        if (SelectedProject != project)
            return;

        var tasks = items.Select(i => new TaskViewModel(i, project)).ToList();
        var isSameProject = _loadedProjectId == project.Id;
        _loadedProjectId = project.Id;
        Open.Load(tasks.Where(t => !t.IsDone), isSameProject);
        Done.Load(tasks.Where(t => t.IsDone), isSameProject);
        project.OpenCount = Open.Items.Count;
        project.DoneCount = Done.Items.Count;
        Reveal(tasks.Find(t => t.Id == _revealId));
    }

    private void Reveal(TaskViewModel? item)
    {
        _revealId = null;
        if (item == null)
            return;

        Filter.Clear();
        item.IsExpanded = true;
        (item.IsDone ? Done : Open).Reveal(item);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task AddItemAsync()
    {
        if (SelectedProject is not { } project || !Draft.CanSave)
            return;

        var draft = Draft;
        Draft = new TaskDraft();

        TodoItem item;
        try
        {
            item = await _store.AddItemAsync(project.Id, draft.ToData());
        }
        catch
        {
            if (SelectedProject == project)
                Draft = draft;
            throw;
        }

        if (SelectedProject != project)
        {
            project.OpenCount++;
            return;
        }

        ShowDone = false;
        if (Open.Items.Any(i => i.Id == item.Id))
            return;

        var task = new TaskViewModel(item, project);
        if (!Filter.Matches(task))
            Filter.Clear();
        Open.Add(task);
        Open.Reveal(task);
        project.OpenCount++;
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task CompleteAsync(TaskViewModel item)
    {
        if (item.IsDone)
            return;

        item.CompletedAt = DateTime.Now;
        item.Project.OpenCount--;
        item.Project.DoneCount++;
        item.IsExpanded = false;
        if (Open.Remove(item))
            Done.Add(item);
        await SaveOrReloadAsync(_store.SetCompletedAsync(item.Id, item.CompletedAt));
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
        await SaveOrReloadAsync(_store.SetCompletedAsync(item.Id, null));
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ToggleImportantAsync(TaskViewModel item)
    {
        item.IsImportant = !item.IsImportant;
        Open.Sync();
        await SaveOrReloadAsync(_store.SetImportantAsync(item.Id, item.IsImportant));
    }

    public async Task SaveOrderAsync()
    {
        if (SelectedProject is not { } project)
            return;

        await SaveOrReloadAsync(_store.SaveOrderAsync(project.Id, Open.CommitRowOrder()));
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
            await LoadProjectsAsync(SelectedProject?.Id);
            throw;
        }
    }

    [RelayCommand]
    private void ToggleItem(TaskViewModel item)
    {
        Open.Rows.AnnounceResize();
        Done.Rows.AnnounceResize();
        item.IsExpanded = !item.IsExpanded;
    }

    [RelayCommand]
    private void ClearSearch() => Search = "";

    [RelayCommand]
    private void GoToProject(TaskViewModel item)
    {
        var isDone = item.IsDone;
        _revealId = item.Id;
        OpenProject(item.Project.Id);
        ShowDone = isDone;
    }

    [RelayCommand]
    private void AddProject() => Dialog = new DialogViewModel
    {
        Kind = DialogKind.Project,
        Heading = "Yeni layihə",
        ConfirmText = "Yarat",
        Draft = new TaskDraft { Color = Palette.Colors[Projects.Count % Palette.Colors.Count].Hex },
        OnConfirm = async draft =>
        {
            var project = new ProjectViewModel(await _store.AddProjectAsync(draft.Title.Trim(), draft.Color));
            Projects.Add(project);
            SelectedProject = project;
        }
    };

    [RelayCommand]
    private void EditProject(ProjectViewModel project) => Dialog = new DialogViewModel
    {
        Kind = DialogKind.Project,
        Heading = "Layihəni dəyiş",
        ConfirmText = "Yadda saxla",
        Draft = new TaskDraft { Title = project.Name, Color = project.Color },
        OnConfirm = async draft =>
        {
            var name = draft.Title.Trim();
            await _store.UpdateProjectAsync(project.Id, name, draft.Color);
            project.Name = name;
            project.Color = draft.Color;
        }
    };

    [RelayCommand]
    private void DeleteProject(ProjectViewModel project) => Dialog = new DialogViewModel
    {
        Kind = DialogKind.Danger,
        Heading = "Layihə silinsin?",
        Message = $"“{project.Name}” layihəsi və içindəki {project.OpenCount + project.DoneCount} iş həmişəlik silinəcək. Bunu geri qaytarmaq olmur.",
        ConfirmText = "Layihəni sil",
        OnConfirm = async _ =>
        {
            await _store.DeleteProjectAsync(project.Id);
            var index = Projects.IndexOf(project);
            Projects.Remove(project);
            SelectedProject = Projects.ElementAtOrDefault(Math.Min(index, Projects.Count - 1));
        }
    };

    [RelayCommand]
    private void EditItem(TaskViewModel item) => Dialog = new DialogViewModel
    {
        Kind = DialogKind.Task,
        Heading = "İşi dəyiş",
        ConfirmText = "Yadda saxla",
        Draft = TaskDraft.From(item),
        OnConfirm = async draft =>
        {
            var data = draft.ToData();
            await _store.UpdateItemAsync(item.Id, data);
            item.Apply(data);
            Open.Sync();
            Done.Sync();
        }
    };

    [RelayCommand]
    private void DeleteItem(TaskViewModel item) => Dialog = new DialogViewModel
    {
        Kind = DialogKind.Danger,
        Heading = "İş silinsin?",
        Message = $"“{item.Title}” həmişəlik silinəcək. Bunu geri qaytarmaq olmur.",
        ConfirmText = "İşi sil",
        OnConfirm = async _ =>
        {
            await _store.DeleteItemAsync(item.Id);
            Open.Remove(item);
            Done.Remove(item);
            SearchResults.Remove(item);
            if (item.IsDone)
                item.Project.DoneCount--;
            else
                item.Project.OpenCount--;
        }
    };

    [RelayCommand]
    private async Task ExportAsync()
    {
        var picker = new SaveFileDialog
        {
            Title = "Nüsxəni harada saxlayaq?",
            Filter = BackupFilter,
            DefaultExt = ".json",
            FileName = $"Islerim {DateTime.Now:yyyy-MM-dd}"
        };
        if (picker.ShowDialog() != true)
            return;

        await _store.ExportAsync(picker.FileName);
        Dialog = new DialogViewModel
        {
            Kind = DialogKind.Info,
            Heading = "Nüsxə saxlanıldı",
            Message = $"Bütün layihələr və işlər bu fayldadır:\n{picker.FileName}"
        };
    }

    [RelayCommand]
    private void Import()
    {
        var picker = new OpenFileDialog { Title = "Nüsxə faylını seçin", Filter = BackupFilter };
        if (picker.ShowDialog() == true)
            ShowImport(picker.FileName);
    }

    public void ShowImport(string path)
    {
        if (Backup.TryRead(path) is not { } backup)
        {
            Dialog = new DialogViewModel
            {
                Kind = DialogKind.Info,
                Heading = "Fayl açılmadı",
                Message = "Bu fayl İşlərim proqramının nüsxəsi deyil və ya zədələnib. Siyahınıza heç nə əlavə edilmədi."
            };
            return;
        }

        Dialog = new DialogViewModel
        {
            Kind = DialogKind.Confirm,
            Heading = "Nüsxədəki işlər əlavə edilsin?",
            Message = $"Faylda {backup.Projects.Count} layihə və {backup.Projects.Sum(p => p.Items.Count)} iş var. "
                + "İndiki işləriniz silinmir, yalnız siyahıda olmayanlar əlavə edilir.",
            ConfirmText = "Əlavə et",
            OnConfirm = async _ =>
            {
                var added = await _store.ImportAsync(backup);
                Search = "";
                await LoadProjectsAsync(SelectedProject?.Id);
                Dialog = new DialogViewModel
                {
                    Kind = DialogKind.Info,
                    Heading = "Hazırdır",
                    Message = added == 0 ? "Fayldakı işlərin hamısı siyahınızda var idi." : $"{added} iş əlavə edildi."
                };
            }
        };
    }

    [RelayCommand]
    private async Task ConfirmDialogAsync()
    {
        if (Dialog is not { } dialog || dialog.HasInput && !dialog.Draft.CanSave)
            return;

        await dialog.OnConfirm(dialog.Draft);
        if (Dialog == dialog)
            Dialog = null;
    }

    [RelayCommand]
    private void CancelDialog() => Dialog = null;
}
