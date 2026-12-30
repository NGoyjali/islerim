using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TodoApp.ViewModels;

public record WeekDay(DateTime Date, List<TaskViewModel> Tasks)
{
    public string Label => DueText.FullDay(Date);
    public bool IsEmpty => Tasks.Count == 0;
}

public partial class MainViewModel
{
    [ObservableProperty]
    public partial List<WeekDay> WeekDays { get; private set; } = [];

    [RelayCommand]
    private Task ShowWeekPageAsync() => ShowPageAsync(Page.Week);

    private async Task ReloadWeekAsync()
    {
        var today = DateTime.Today;
        var items = await _store.GetWeekAsync(today);
        if (Page != Page.Week)
            return;

        var projects = Projects.ToDictionary(p => p.Id);
        var days = items.Where(i => projects.ContainsKey(i.ProjectId))
            .ToLookup(i => i.DueAt!.Value.Date, i => new TaskViewModel(i, projects[i.ProjectId]));
        WeekDays = Enumerable.Range(0, 7).Select(offset => today.AddDays(offset))
            .Select(date => new WeekDay(date, days[date].ToList())).ToList();
    }

    public async Task MoveToDayAsync(TaskViewModel task, WeekDay day)
    {
        if (!ShowWeek || !WeekDays.Contains(day) || task.DueAt?.Date == day.Date)
            return;
        await _store.MoveToDayAsync(task.Id, day.Date);
        await RefreshTodayCountAsync();
        await ReloadWeekAsync();
    }
}
