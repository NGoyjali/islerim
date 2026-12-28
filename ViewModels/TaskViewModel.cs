using System.Collections.ObjectModel;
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
            item.RepeatMinutes, item.Recurrence));
        Steps = new ObservableCollection<StepViewModel>(item.Steps.Select(s => new StepViewModel(s, this)));
        Files = new ObservableCollection<FileViewModel>(item.Files.Select(f => new FileViewModel(f, this)));
        Steps.CollectionChanged += (_, _) => RefreshSteps();
    }

    public int Id { get; }
    public ProjectViewModel Project { get; }
    public int SortOrder { get; set; }
    public ObservableCollection<StepViewModel> Steps { get; }
    public ObservableCollection<FileViewModel> Files { get; }
    public string StepsLabel => Steps.Count == 0 ? "" : $"{Steps.Count(s => s.IsDone)}/{Steps.Count}";

    [ObservableProperty]
    public partial string NewStep { get; set; } = "";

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
    [NotifyPropertyChangedFor(nameof(IsDone), nameof(DateText), nameof(IsOverdue), nameof(DueLabel), nameof(HasRepeat),
        nameof(RecurrenceLabel))]
    public partial DateTime? CompletedAt { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ExpandHint))]
    public partial bool IsExpanded { get; set; }

    [ObservableProperty]
    public partial bool IsDragging { get; set; }

    public DateTime? DueAt { get; private set; }
    public bool DueHasTime { get; private set; }
    public int? RepeatMinutes { get; private set; }
    public Recurrence Recurrence { get; private set; }

    public string ExpandHint => IsExpanded ? "Bağla" : "Ətraflı bax";

    public (DateTime When, bool HasTime) Moment =>
        CompletedAt is { } completedAt ? (completedAt, true)
        : DueAt is { } dueAt ? (dueAt, DueHasTime)
        : (_createdAt, true);

    public bool IsDone => CompletedAt != null;
    public bool HasDue => DueAt != null;
    public bool HasRepeat => !IsDone && RepeatMinutes != null;
    public string RecurrenceLabel =>
        !IsDone && Recurrence != Recurrence.None && DueAt is { } dueAt ? $"Dövri iş: {RecurrenceText.Label(Recurrence, dueAt)}" : "";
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
        Recurrence = data.DueAt == null ? Recurrence.None : data.Recurrence;
        OnPropertyChanged(nameof(RecurrenceLabel));
        OnPropertyChanged(nameof(HasDue));
        OnPropertyChanged(nameof(HasRepeat));
        OnPropertyChanged(nameof(RepeatLabel));
        RefreshDue();
    }

    public void ClearRecurrence()
    {
        Recurrence = Recurrence.None;
        OnPropertyChanged(nameof(RecurrenceLabel));
    }

    public void RefreshSteps() => OnPropertyChanged(nameof(StepsLabel));

    public void RefreshDue()
    {
        OnPropertyChanged(nameof(IsOverdue));
        OnPropertyChanged(nameof(DueLabel));
    }
}
