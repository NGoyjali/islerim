using CommunityToolkit.Mvvm.ComponentModel;
using TodoApp.Data;

namespace TodoApp.ViewModels;

public partial class TaskViewModel : ObservableObject
{
    private readonly DateTime _createdAt;

    public TaskViewModel(TodoItem item, ProjectViewModel project)
    {
        Id = item.Id;
        Project = project;
        _createdAt = item.CreatedAt;
        SortOrder = item.SortOrder;
        CompletedAt = item.CompletedAt;
        Apply(new TaskData(item.Title, item.Description, item.Color, item.IsImportant, item.DueAt, item.DueHasTime,
            item.RepeatMinutes));
    }

    public int Id { get; }
    public ProjectViewModel Project { get; }
    public int SortOrder { get; set; }

    [ObservableProperty]
    public partial string Title { get; private set; } = "";

    [ObservableProperty]
    public partial string Description { get; private set; } = "";

    [ObservableProperty]
    public partial string Color { get; private set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ImportantHint))]
    public partial bool IsImportant { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDone), nameof(DateText), nameof(IsOverdue), nameof(DueLabel), nameof(HasRepeat))]
    public partial DateTime? CompletedAt { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ExpandHint))]
    public partial bool IsExpanded { get; set; }

    [ObservableProperty]
    public partial bool IsDragging { get; set; }

    public DateTime? DueAt { get; private set; }
    public bool DueHasTime { get; private set; }
    public int? RepeatMinutes { get; private set; }

    public string ExpandHint => IsExpanded ? "Bağla" : "Ətraflı bax";

    public (DateTime When, bool HasTime) Moment =>
        CompletedAt is { } completedAt ? (completedAt, true)
        : DueAt is { } dueAt ? (dueAt, DueHasTime)
        : (_createdAt, true);

    public bool IsDone => CompletedAt != null;
    public bool HasDue => DueAt != null;
    public bool HasRepeat => !IsDone && RepeatMinutes != null;
    public string RepeatLabel => $"Hər {RepeatMinutes} dəqiqədən bir xatırladılır";
    public bool IsOverdue => !IsDone && DueAt is { } dueAt && DueText.IsOverdue(dueAt, DueHasTime);
    public string ImportantHint => IsImportant ? "Vacib işarəsini götür" : "Vacib et";

    public string DueLabel => DueAt is { } dueAt
        ? $"{(IsOverdue ? "Gecikib" : "Son tarix")}: {DueText.Format(dueAt, DueHasTime)}"
        : "";

    public string DateText => CompletedAt is { } completedAt
        ? $"Tamamlandı: {DueText.FullDate(completedAt)}"
        : $"Əlavə edildi: {DueText.FullDate(_createdAt)}";

    public void Apply(TaskData data)
    {
        Title = data.Title;
        Description = data.Description;
        Color = data.Color;
        IsImportant = data.IsImportant;
        DueAt = data.DueAt;
        DueHasTime = data.DueHasTime;
        RepeatMinutes = data.RepeatMinutes;
        OnPropertyChanged(nameof(HasDue));
        OnPropertyChanged(nameof(HasRepeat));
        OnPropertyChanged(nameof(RepeatLabel));
        RefreshDue();
    }

    public void RefreshDue()
    {
        OnPropertyChanged(nameof(IsOverdue));
        OnPropertyChanged(nameof(DueLabel));
    }
}
