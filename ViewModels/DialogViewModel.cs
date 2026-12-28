using TodoApp.Data;

namespace TodoApp.ViewModels;

public enum DialogKind
{
    Info,
    Confirm,
    Danger,
    Project,
    Task
}

public class DialogViewModel
{
    public required DialogKind Kind { get; init; }
    public required string Heading { get; init; }
    public string ConfirmText { get; init; } = "Oldu";
    public string Message { get; init; } = "";
    public TaskDraft Draft { get; init; } = new();
    public Func<TaskDraft, Task> OnConfirm { get; init; } = _ => Task.CompletedTask;

    public bool HasMessage => Message.Length > 0;
    public bool HasInput => Kind is DialogKind.Project or DialogKind.Task;
    public bool IsProject => Kind == DialogKind.Project;
    public bool IsTask => Kind == DialogKind.Task;
    public bool IsDanger => Kind == DialogKind.Danger;
    public bool CanCancel => Kind != DialogKind.Info;
    public string NameLabel => IsProject ? "Layihənin adı" : "İşin adı";
    public int NameMaxLength => IsProject ? 100 : 200;
}
