using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoApp.Data;
using TodoApp.Languages;

namespace TodoApp.ViewModels;

public enum Page
{
    Project,
    Today,
    Week,
    Report,
    Languages
}

public partial class MainViewModel : ObservableObject
{
    private readonly TodoStore _store;
    private int _searchVersion;
    private int? _loadedProjectId;
    private int? _revealId;

    public MainViewModel(TodoStore store)
    {
        _store = store;
        Open = new TaskBoard(false, Filter);
        Done = new TaskBoard(true, Filter);
        Today = new TaskBoard(false, new TaskFilter(), "today.empty");
        Report = new ReportViewModel(store, id => Projects.FirstOrDefault(p => p.Id == id));
        Texts.Changed += Retranslate;
    }

    public ObservableCollection<ProjectViewModel> Projects { get; } = [];
    public UpdateViewModel? Update { get; set; }
    public Action? QuickAddRequested { get; set; }

    public bool IsIdle =>
        Dialog == null && string.IsNullOrWhiteSpace(Draft.Title) && string.IsNullOrWhiteSpace(Draft.Description);

    public TaskFilter Filter { get; } = new();
    public TaskBoard Open { get; }
    public TaskBoard Done { get; }
    public TaskBoard Today { get; }
    public ReportViewModel Report { get; }
    public LanguagesViewModel Languages { get; } = new();
    public ObservableCollection<TaskViewModel> SearchResults { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWelcome))]
    public partial bool IsLoaded { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowProject), nameof(ShowToday), nameof(ShowWeek), nameof(ShowReport), nameof(ShowLanguages), nameof(ShowWelcome), nameof(ShowsProjectNames))]
    public partial Page Page { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowProject), nameof(ShowWelcome))]
    public partial ProjectViewModel? SelectedProject { get; set; }

    [ObservableProperty]
    public partial bool ShowDone { get; set; }

    [ObservableProperty]
    public partial TaskDraft Draft { get; set; } = new();

    [ObservableProperty]
    public partial string Search { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowProject), nameof(ShowToday), nameof(ShowWeek), nameof(ShowReport), nameof(ShowLanguages), nameof(ShowWelcome), nameof(ShowsProjectNames))]
    public partial bool IsSearching { get; private set; }

    [ObservableProperty]
    public partial string SearchSummary { get; private set; } = "";

    [ObservableProperty]
    public partial int TodayCount { get; private set; }

    [ObservableProperty]
    public partial DialogViewModel? Dialog { get; set; }

    public bool ShowProject => !IsSearching && Page == Page.Project && SelectedProject != null;
    public bool ShowToday => !IsSearching && Page == Page.Today;
    public bool ShowWeek => !IsSearching && Page == Page.Week;
    public bool ShowReport => !IsSearching && Page == Page.Report;
    public bool ShowLanguages => !IsSearching && Page == Page.Languages;
    public bool ShowWelcome => IsLoaded && !IsSearching && Page == Page.Project && SelectedProject == null;
    public bool ShowsProjectNames => IsSearching || Page == Page.Today;
    public string TodayTitle => DueText.FullDay(DateTime.Today);

    public async Task LoadAsync()
    {
        await _store.InitializeAsync();
        TodayCount = await _store.CountTodayAsync();
        if (TodayCount > 0)
            Page = Page.Today;
        await LoadProjectsAsync();
        IsLoaded = true;
    }

    public void OpenProject(int projectId)
    {
        Search = "";
        SelectedProject = Projects.FirstOrDefault(p => p.Id == projectId) ?? SelectedProject;
        ShowDone = false;
    }

    public async Task OpenTaskAsync(int projectId, int taskId)
    {
        if (Dialog != null)
            return;

        _revealId = taskId;
        var isSameProject = !IsSearching && SelectedProject?.Id == projectId;
        OpenProject(projectId);
        if (isSameProject)
            await ReloadPageAsync();
    }

    public async Task RefreshDueAsync()
    {
        Open.RefreshDue();
        Done.RefreshDue();
        Today.RefreshDue();
        foreach (var item in SearchResults)
            item.RefreshDue();

        var count = await _store.CountTodayAsync();
        var isChanged = count != TodayCount;
        TodayCount = count;
        OnPropertyChanged(nameof(TodayTitle));
        if (ShowWeek && WeekDays.FirstOrDefault()?.Date != DateTime.Today)
            await ReloadWeekAsync();
        if (isChanged && ShowToday && count != Today.Items.Count)
            await ReloadPageAsync();
    }

    [RelayCommand]
    private Task ShowTodayPageAsync() => ShowPageAsync(Page.Today);

    [RelayCommand]
    private Task ShowReportPageAsync()
    {
        Report.ResetWeek();
        return ShowPageAsync(Page.Report);
    }

    [RelayCommand]
    private Task ShowLanguagesPageAsync() => ShowPageAsync(Page.Languages);

    [RelayCommand]
    private void AddLanguage()
    {
        var draft = new TaskDraft();
        var picker = new LanguagePicker(draft);
        Dialog = new DialogViewModel
        {
            Kind = DialogKind.Language,
            Heading = Texts.Get("language.new"),
            Message = Texts.Get("language.nameHint"),
            ConfirmText = Texts.Get("language.create"),
            Draft = draft,
            Languages = picker,
            OnConfirm = async _ =>
            {
                Languages.Add(draft.Title.Trim(), picker.Culture);
                await ShowPageAsync(Page.Languages);
            }
        };
    }

    [RelayCommand]
    private void DeleteLanguage()
    {
        var language = Languages.Current;
        Dialog = new DialogViewModel
        {
            Kind = DialogKind.Danger,
            Heading = Texts.Get("language.deleteTitle"),
            Message = Texts.Format("language.deleteMessage", language.Name),
            ConfirmText = Texts.Get("language.delete"),
            OnConfirm = _ =>
            {
                Languages.Delete(language);
                return Task.CompletedTask;
            }
        };
    }

    private async void Retranslate()
    {
        Open.Retranslate();
        Done.Retranslate();
        Today.Retranslate();
        WeekDays = WeekDays.Select(day => day with { }).ToList();
        foreach (var project in Projects)
            project.Retranslate();
        foreach (var item in SearchResults)
            item.Retranslate();
        Draft.Retranslate();
        Filter.Retranslate();
        OnPropertyChanged(nameof(TodayTitle));
        if (SearchSummary.Length > 0)
            SearchSummary = SummaryOf(SearchResults.Count);
        if (Page == Page.Report)
            await Report.LoadAsync();
    }

    partial void OnPageChanged(Page value)
    {
        if (value != Page.Languages)
            Languages.Close();
    }

    private async Task ShowPageAsync(Page page)
    {
        Page = page;
        SelectedProject = null;
        Search = "";
        await ReloadPageAsync();
    }

    private async Task LoadProjectsAsync()
    {
        var page = Page;
        var selectedId = SelectedProject?.Id;
        var summaries = await _store.GetProjectsAsync();
        Projects.Clear();
        foreach (var summary in summaries)
            Projects.Add(new ProjectViewModel(summary.Project, summary.OpenCount, summary.DoneCount));

        if (page == Page.Project)
            SelectedProject = Projects.FirstOrDefault(p => p.Id == selectedId) ?? Projects.FirstOrDefault();
        else
            await ReloadPageAsync();
        await RefreshTodayCountAsync();
    }

    private async Task RefreshTodayCountAsync() => TodayCount = await _store.CountTodayAsync();

    async partial void OnSelectedProjectChanged(ProjectViewModel? value)
    {
        ShowDone = false;
        Filter.Clear();
        Draft = new TaskDraft();
        if (value != null)
            Page = Page.Project;
        else if (Page != Page.Project)
        {
            Open.Clear();
            Done.Clear();
            return;
        }
        Today.Clear();

        if (IsSearching)
            Search = "";
        else
            await ReloadPageAsync();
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
                await ReloadPageAsync();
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
            .Where(i => projects.ContainsKey(i.ProjectId) && SearchText.Matches(SearchableText(i), words))
            .OrderBy(i => i.CompletedAt != null)
            .ThenByDescending(i => i.IsImportant)
            .ThenBy(i => i.ProjectId)
            .ThenBy(i => i.SortOrder)
            .ThenByDescending(i => i.Id)
            .ToList();

        SearchResults.Clear();
        foreach (var item in found)
            SearchResults.Add(new TaskViewModel(item, projects[item.ProjectId]));
        SearchSummary = SummaryOf(found.Count);
    }

    private static string SummaryOf(int count) => count == 0 ? Texts.Get("search.none") : Texts.Format("search.found", count);

    private static string SearchableText(TodoItem item) =>
        string.Join('\n', item.Steps.Select(s => s.Title).Prepend(item.Description).Prepend(item.Title));

    private Task ReloadPageAsync() => Page switch
    {
        Page.Today => ReloadTodayAsync(),
        Page.Week => ReloadWeekAsync(),
        Page.Report => Report.LoadAsync(),
        Page.Languages => OpenLanguagesAsync(),
        _ => ReloadProjectAsync(SelectedProject)
    };

    private Task OpenLanguagesAsync()
    {
        Languages.Open();
        return Task.CompletedTask;
    }

    private async Task ReloadTodayAsync()
    {
        var items = await _store.GetTodayItemsAsync();
        if (Page != Page.Today)
            return;

        var projects = Projects.ToDictionary(p => p.Id);
        Today.Load(
            items.Where(i => projects.ContainsKey(i.ProjectId)).Select(i => new TaskViewModel(i, projects[i.ProjectId])),
            true);
    }

    private async Task ReloadProjectAsync(ProjectViewModel? project)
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
        ShowDone = item.IsDone;
        item.IsExpanded = true;
        (item.IsDone ? Done : Open).Reveal(item);
    }

    [RelayCommand]
    private void OpenQuickAdd() => QuickAddRequested?.Invoke();

    [RelayCommand]
    private void ClearSearch() => Search = "";

    [RelayCommand]
    private Task GoToProjectAsync(TaskViewModel item) => OpenTaskAsync(item.Project.Id, item.Id);
}
