using CommunityToolkit.Mvvm.ComponentModel;
using TodoApp.Data;

namespace TodoApp.ViewModels;

public partial class StepViewModel(TaskStep step, TaskViewModel task) : ObservableObject
{
    public int Id { get; } = step.Id;
    public string Title { get; } = step.Title;
    public TaskViewModel Task { get; } = task;

    [ObservableProperty]
    public partial bool IsDone { get; set; } = step.IsDone;
}

public record FileViewModel(TaskFile File, TaskViewModel Task)
{
    public string Name => File.Name;
}
