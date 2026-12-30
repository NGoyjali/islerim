using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoApp.Data;
using TodoApp.Languages;

namespace TodoApp.ViewModels;

public record ReportDay(string Label, string FullName, int Count, double BarHeight, bool IsToday)
{
    public string Hint => Texts.Format("report.countHint", FullName, Count);
}

public record ReportProject(string Name, string Color, int Count, double Percent)
{
    public string Hint => Texts.Format("report.countHint", Name, Count);
}

public partial class ReportViewModel(TodoStore store, Func<int, ProjectViewModel?> findProject) : ObservableObject
{
    private const double MaxBarHeight = 150;

    private static DateTime ThisWeek => DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title))]
    [NotifyCanExecuteChangedFor(nameof(NextWeekCommand))]
    public partial DateTime Week { get; private set; } = ThisWeek;

    [ObservableProperty]
    public partial int Total { get; private set; }

    [ObservableProperty]
    public partial string Comparison { get; private set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProjects))]
    public partial IReadOnlyList<ReportProject> Projects { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<ReportDay> Days { get; private set; } = [];

    public bool HasProjects => Projects.Count > 0;

    public string Title => $"{DueText.ShortDate(Week)} – {DueText.ShortDate(Week.AddDays(6))}";

    public void ResetWeek() => Week = ThisWeek;

    public async Task LoadAsync()
    {
        var week = Week;
        var items = await store.GetCompletedAsync(week.AddDays(-7), week.AddDays(7));
        if (week != Week)
            return;

        var current = items.Where(i => i.CompletedAt >= week).ToList();
        var previous = items.Count - current.Count;
        var counts = Enumerable.Range(0, 7)
            .Select(d => current.Count(i => i.CompletedAt.Date == week.AddDays(d)))
            .ToList();
        var highest = Math.Max(1, counts.Max());
        Days = counts
            .Select((count, d) => new ReportDay(
                Texts.Culture.DateTimeFormat.AbbreviatedDayNames[(d + 1) % 7], DueText.FullDay(week.AddDays(d)), count,
                count == 0 ? 0 : Math.Max(6, MaxBarHeight * count / highest), week.AddDays(d) == DateTime.Today))
            .ToList();

        var projects = current
            .GroupBy(i => i.ProjectId)
            .Select(g => (Project: findProject(g.Key), Count: g.Count()))
            .Where(g => g.Project != null)
            .OrderByDescending(g => g.Count)
            .ThenBy(g => g.Project!.Id)
            .ToList();
        var largest = projects.Count == 0 ? 1 : projects[0].Count;
        Projects = projects
            .Select(g => new ReportProject(g.Project!.Name, g.Project.Color, g.Count, 100d * g.Count / largest))
            .ToList();

        OnPropertyChanged(nameof(Title));
        Total = current.Count;
        var difference = current.Count - previous;
        Comparison = difference switch
        {
            0 => Texts.Get("report.same"),
            > 0 => Texts.Format("report.more", difference),
            _ => Texts.Format("report.less", -difference)
        };
    }

    [RelayCommand]
    private Task PreviousWeekAsync() => MoveAsync(-7);

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private Task NextWeekAsync() => MoveAsync(7);

    private bool CanGoNext() => Week < ThisWeek;

    private Task MoveAsync(int days)
    {
        Week = Week.AddDays(days);
        return LoadAsync();
    }
}
