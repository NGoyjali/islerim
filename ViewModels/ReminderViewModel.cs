using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using TodoApp.Data;

namespace TodoApp.ViewModels;

public record ReminderRow(int Id, int ProjectId, string Title, string Reason);

public partial class ReminderViewModel(MainViewModel main, Action openMain)
{
    public ObservableCollection<ReminderRow> Rows { get; } = [];

    public void Add(IEnumerable<TodoItem> items)
    {
        foreach (var item in items)
        {
            Remove(item.Id);
            Rows.Insert(0, new ReminderRow(item.Id, item.ProjectId, item.Title, Reason(item)));
        }
    }

    private static string Reason(TodoItem item) =>
        item.DueAt is { } dueAt ? $"Son tarix: {DueText.Format(dueAt, item.DueHasTime)}"
        : item.RepeatMinutes is { } minutes ? $"Hər {minutes} dəqiqədən bir xatırladılır"
        : "Xatırlatma";

    private void Remove(int id)
    {
        if (Rows.FirstOrDefault(r => r.Id == id) is { } row)
            Rows.Remove(row);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task CompleteAsync(ReminderRow row)
    {
        Rows.Remove(row);
        await main.CompleteByIdAsync(row.Id);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task SnoozeAsync(ReminderRow row)
    {
        Rows.Remove(row);
        await main.SnoozeAsync(row.Id);
    }

    [RelayCommand]
    private async Task OpenAsync(ReminderRow row)
    {
        Rows.Remove(row);
        openMain();
        await main.OpenTaskAsync(row.ProjectId, row.Id);
    }

    [RelayCommand]
    private void CloseAll() => Rows.Clear();
}
