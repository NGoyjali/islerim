using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoApp.Languages;

namespace TodoApp.ViewModels;

public partial class TaskFilter : ObservableObject
{
    private bool _isClearing;

    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    [ObservableProperty]
    public partial string Title { get; set; } = "";

    [ObservableProperty]
    public partial string Description { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DayLabel))]
    public partial DateTime? Day { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsTimeWrong))]
    public partial string Time { get; set; } = "";

    public event Action? Changed;

    public string DayLabel => Day is { } day ? DueText.Format(day, false) : Texts.Get("filter.anyDay");
    public bool IsTimeWrong => !string.IsNullOrWhiteSpace(Time) && ClockText.Parse(Time) == null;

    public bool IsActive =>
        !string.IsNullOrWhiteSpace(Title)
        || !string.IsNullOrWhiteSpace(Description)
        || Day != null
        || ClockText.Parse(Time) != null;

    public string Label => IsActive ? Texts.Get("filter.active") : Texts.Get("filter.label");

    public bool Matches(TaskViewModel item)
    {
        if (!SearchText.Matches(item.Title, SearchText.ToWords(Title))
            || !SearchText.Matches(item.Description, SearchText.ToWords(Description)))
            return false;

        var (moment, hasTime) = item.Moment;
        if (Day is { } day && moment.Date != day.Date)
            return false;

        return ClockText.Parse(Time) is not { } time
            || hasTime && moment.Hour == time.Hour && (time.Minute == null || moment.Minute == time.Minute);
    }

    [RelayCommand]
    private void ClearDay() => Day = null;

    [RelayCommand]
    public void Clear()
    {
        if (!IsActive && Time.Length == 0)
            return;

        _isClearing = true;
        Title = "";
        Description = "";
        Day = null;
        Time = "";
        _isClearing = false;
        NotifyChanged();
    }

    public void Retranslate()
    {
        OnPropertyChanged(nameof(DayLabel));
        OnPropertyChanged(nameof(Label));
    }

    partial void OnTitleChanged(string value) => NotifyChanged();

    partial void OnDescriptionChanged(string value) => NotifyChanged();

    partial void OnDayChanged(DateTime? value) => NotifyChanged();

    partial void OnTimeChanged(string value) => NotifyChanged();

    private void NotifyChanged()
    {
        if (_isClearing)
            return;

        OnPropertyChanged(nameof(IsActive));
        OnPropertyChanged(nameof(Label));
        Changed?.Invoke();
    }
}
