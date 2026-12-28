namespace TodoApp.Data;

public class Project
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Color { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public List<TodoItem> Items { get; set; } = [];
}

public class TodoItem
{
    public const int MaxRepeatMinutes = 10080;

    public int Id { get; set; }
    public int ProjectId { get; set; }
    public Project? Project { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Color { get; set; } = "";
    public bool IsImportant { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? DueAt { get; set; }
    public bool DueHasTime { get; set; }
    public int? RepeatMinutes { get; set; }
    public DateTime? RemindAt { get; set; }
    public Recurrence Recurrence { get; set; }
    public int RecurrenceDay { get; set; }
    public DateTime? DeletedAt { get; set; }
    public List<TaskStep> Steps { get; set; } = [];
    public List<TaskFile> Files { get; set; } = [];

    public void SetReminder(DateTime? dueAt, bool hasTime, int? repeatMinutes)
    {
        if (DueAt == dueAt && DueHasTime == hasTime && RepeatMinutes == repeatMinutes)
            return;

        DueAt = dueAt;
        DueHasTime = hasTime;
        RepeatMinutes = repeatMinutes;
        var remindAt = hasTime ? dueAt : dueAt?.Date.AddHours(9);
        RemindAt = remindAt > DateTime.Now ? remindAt : NextRepeat();
    }

    public void ScheduleNextReminder() => RemindAt = NextRepeat();

    private DateTime? NextRepeat() => RepeatMinutes is { } minutes ? DateTime.Now.AddMinutes(minutes) : null;

    public void SetRecurrence(Recurrence recurrence)
    {
        var day = DueAt?.Day ?? 0;
        if (recurrence != Recurrence || DueAt == null || day != Math.Min(RecurrenceDay, DateTime.DaysInMonth(DueAt.Value.Year, DueAt.Value.Month)))
            RecurrenceDay = day;
        Recurrence = DueAt == null ? Recurrence.None : recurrence;
    }

    public TodoItem? TakeNextOccurrence()
    {
        if (Recurrence == Recurrence.None || DueAt is not { } dueAt)
            return null;

        var next = new TodoItem
        {
            ProjectId = ProjectId,
            Title = Title,
            Description = Description,
            Color = Color,
            IsImportant = IsImportant,
            SortOrder = SortOrder,
            CreatedAt = DateTime.Now,
            Recurrence = Recurrence,
            RecurrenceDay = RecurrenceDay,
            Steps = Steps.Select(s => new TaskStep { Title = s.Title, SortOrder = s.SortOrder }).ToList()
        };
        next.SetReminder(RecurrenceDates.Next(dueAt, Recurrence, RecurrenceDay, DateTime.Today), DueHasTime, RepeatMinutes);
        Recurrence = Recurrence.None;
        return next;
    }
}

public class TaskStep
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public string Title { get; set; } = "";
    public bool IsDone { get; set; }
    public int SortOrder { get; set; }
}

public class TaskFile
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public string Name { get; set; } = "";
    public string StoredFolder { get; set; } = "";
    public DateTime AddedAt { get; set; }
}
