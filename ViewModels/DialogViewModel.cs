using TodoApp.Data;
using TodoApp.Languages;

namespace TodoApp.ViewModels;

public enum DialogKind
{
    Info,
    Confirm,
    Danger,
    Project,
    Task,
    Language
}

public class DialogViewModel
{
    public required DialogKind Kind { get; init; }
    public required string Heading { get; init; }
    public string ConfirmText { get; init; } = Texts.Get("dialog.ok");
    public string Message { get; init; } = "";
    public TaskDraft Draft { get; init; } = new();
    public LanguagePicker? Languages { get; init; }
    public Func<TaskDraft, Task> OnConfirm { get; init; } = _ => Task.CompletedTask;

    public bool HasMessage => Message.Length > 0;
    public bool HasInput => Kind is DialogKind.Project or DialogKind.Task or DialogKind.Language;
    public bool IsProject => Kind == DialogKind.Project;
    public bool IsTask => Kind == DialogKind.Task;
    public bool IsLanguage => Kind == DialogKind.Language;
    public bool IsDanger => Kind == DialogKind.Danger;
    public bool CanCancel => Kind != DialogKind.Info;
    public string NameLabel => Texts.Get(IsProject ? "project.name" : IsLanguage ? "language.name" : "task.name");
    public int NameMaxLength => IsProject ? 100 : IsLanguage ? 40 : 200;
}
