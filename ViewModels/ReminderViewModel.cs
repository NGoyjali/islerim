using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoApp.Data;
using TodoApp.Languages;

namespace TodoApp.ViewModels;

public class ReminderRow(TodoItem item) : ObservableObject
{
    public int Id => item.Id;
    public int ProjectId => item.ProjectId;
    public string Title => item.Title;

    public string Reason =>
        item.DueAt is { } dueAt ? Texts.Format("task.due", DueText.Format(dueAt, item.DueHasTime))
        : item.RepeatMinutes is { } minutes ? Texts.Format("task.reminding", minutes)
        : Texts.Get("reminder.title");

    public void Retranslate() => OnPropertyChanged(nameof(Reason));
}

public partial class ReminderViewModel
{
    private readonly MainViewModel _main;
    private readonly Action _openMain;

    public ReminderViewModel(MainViewModel main, Action openMain)
    {
        _main = main;
        _openMain = openMain;
        Texts.Changed += () =>
        {
            foreach (var row in Rows)
                row.Retranslate();
        };
    }

    public ObservableCollection<ReminderRow> Rows { get; } = [];

    public void Add(IEnumerable<TodoItem> items)
    {
        foreach (var item in items)
        {
            Remove(item.Id);
            Rows.Insert(0, new ReminderRow(item));
        }
    }

    private void Remove(int id)
    {
        if (Rows.FirstOrDefault(r => r.Id == id) is { } row)
            Rows.Remove(row);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task CompleteAsync(ReminderRow row)
    {
        Rows.Remove(row);
        await _main.CompleteByIdAsync(row.Id);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task SnoozeAsync(ReminderRow row) => SnoozeForAsync(row, 10);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task SnoozeHalfHourAsync(ReminderRow row) => SnoozeForAsync(row, 30);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task SnoozeHourAsync(ReminderRow row) => SnoozeForAsync(row, 60);

    private Task SnoozeForAsync(ReminderRow row, int minutes)
    {
        Rows.Remove(row);
        return _main.SnoozeAsync(row.Id, minutes);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task SnoozeTomorrowAsync(ReminderRow row)
    {
        Rows.Remove(row);
        return _main.SnoozeUntilTomorrowAsync(row.Id);
    }

    [RelayCommand]
    private async Task OpenAsync(ReminderRow row)
    {
        Rows.Remove(row);
        _openMain();
        await _main.OpenTaskAsync(row.ProjectId, row.Id);
    }

    [RelayCommand]
    private void CloseAll() => Rows.Clear();
}
