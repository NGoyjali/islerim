using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TodoApp.ViewModels;

public partial class DayGroup(DateTime day, bool isExpanded, Action changed) : ObservableObject
{
    public static readonly DateTime Overdue = DateTime.MinValue;
    public static readonly DateTime NoDate = DateTime.MaxValue.Date;

    public DateTime Day { get; } = day;
    public bool IsOverdue => Day == Overdue;

    [ObservableProperty]
    public partial string Title { get; private set; } = "";

    [ObservableProperty]
    public partial int Count { get; private set; }

    [ObservableProperty]
    public partial bool IsExpanded { get; set; } = isExpanded;

    public void Update(int count)
    {
        Count = count;
        Title = Day == Overdue ? "Gecikənlər" : Day == NoDate ? "Tarixi seçilməyib" : DueText.DayTitle(Day);
    }

    [RelayCommand]
    private void Toggle()
    {
        IsExpanded = !IsExpanded;
        changed();
    }
}
