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
}
