namespace TodoApp.ViewModels;

public record ToastViewModel(string Text, TaskViewModel? Deleted = null)
{
    public bool CanUndo => Deleted != null;
}
