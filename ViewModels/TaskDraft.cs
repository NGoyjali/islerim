using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoApp.Data;

namespace TodoApp.ViewModels;

public partial class TaskDraft : ObservableObject
{
    private bool _isAutoDate;
    private bool _isSettingAutoDate;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    public partial string Title { get; set; } = "";

    [ObservableProperty]
    public partial string Description { get; set; } = "";

    [ObservableProperty]
    public partial string Color { get; set; } = "";

    [ObservableProperty]
    public partial bool IsImportant { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRecurrence), nameof(RecurrenceLabel))]
    public partial Recurrence Recurrence { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDue), nameof(DueLabel), nameof(IsTimeWrong), nameof(CanSave), nameof(RecurrenceLabel))]
    public partial DateTime? DueDate { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DueLabel), nameof(IsTimeWrong), nameof(CanSave))]
    public partial string DueTime { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRepeat), nameof(RepeatLabel), nameof(IsRepeatWrong), nameof(CanSave))]
    public partial string RepeatText { get; set; } = "";

    public bool CanSave => !string.IsNullOrWhiteSpace(Title) && !IsTimeWrong && !IsRepeatWrong;

    public bool HasDue => DueDate != null;
    public bool IsTimeWrong => !string.IsNullOrWhiteSpace(DueTime) && ParseTime(DueTime) == null;

    public string DueLabel =>
        IsTimeWrong ? "Saatı düzəldin"
        : DueAt is { } dueAt ? $"Son tarix: {DueText.Format(dueAt, Time != null)}"
        : "Son tarix seç";

    public bool HasRepeat => !string.IsNullOrWhiteSpace(RepeatText);
    public bool IsRepeatWrong => HasRepeat && RepeatMinutes == null;

    public string RepeatLabel =>
        IsRepeatWrong ? "Dəqiqəni düzəldin"
        : RepeatMinutes is { } minutes ? $"Hər {minutes} dəqiqədən bir"
        : "Təkrar xatırlat";

    private TimeSpan? Time => HasDue ? ParseTime(DueTime) : null;
    private DateTime? DueAt => DueDate?.Date + (Time ?? TimeSpan.Zero);

    private int? RepeatMinutes =>
        int.TryParse(RepeatText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var minutes)
        && minutes is >= 1 and <= TodoItem.MaxRepeatMinutes
            ? minutes
            : null;

    public void NormalizeTime()
    {
        if (ParseTime(DueTime) is { } time)
            DueTime = time.ToString(@"hh\:mm");
    }

    public bool HasRecurrence => Recurrence != Recurrence.None;
    public string RecurrenceLabel => HasRecurrence && DueDate is { } date ? RecurrenceText.Label(Recurrence, date) : "Dövri iş";

    partial void OnRecurrenceChanged(Recurrence value)
    {
        if (value != Recurrence.None && DueDate == null)
            DueDate = DateTime.Today;
    }

    partial void OnDueDateChanged(DateTime? value)
    {
        _isAutoDate = _isSettingAutoDate;
        if (value == null)
            Recurrence = Recurrence.None;
    }

    partial void OnDueTimeChanged(string value)
    {
        if (DueDate != null && !_isAutoDate)
            return;

        if (ParseTime(value) is { } time)
            SetAutoDate(DateTime.Today + time > DateTime.Now ? DateTime.Today : DateTime.Today.AddDays(1));
        else if (string.IsNullOrWhiteSpace(value))
            SetAutoDate(null);
    }

    private void SetAutoDate(DateTime? date)
    {
        _isSettingAutoDate = true;
        DueDate = date;
        _isSettingAutoDate = false;
        _isAutoDate = date != null;
    }

    [RelayCommand]
    private void PickTime(string time) => DueTime = time;

    [RelayCommand]
    private void ClearDue()
    {
        DueTime = "";
        DueDate = null;
    }

    [RelayCommand]
    private void ClearRepeat() => RepeatText = "";

    public static TaskDraft From(TaskViewModel item) => new()
    {
        Title = item.Title,
        Description = item.Description,
        Color = item.Color,
        IsImportant = item.IsImportant,
        DueDate = item.DueAt?.Date,
        DueTime = item is { DueAt: { } dueAt, DueHasTime: true } ? dueAt.ToString("HH\\:mm") : "",
        RepeatText = item.RepeatMinutes?.ToString(CultureInfo.InvariantCulture) ?? "",
        Recurrence = item.Recurrence
    };

    public TaskData ToData() =>
        new(Title.Trim(), Description.Trim(), Color, IsImportant, DueAt, Time != null, RepeatMinutes, Recurrence);

    private static TimeSpan? ParseTime(string text) =>
        ClockText.Parse(text) is { } time ? new TimeSpan(time.Hour, time.Minute ?? 0, 0) : null;
}
