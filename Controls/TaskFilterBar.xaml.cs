using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace TodoApp.Controls;

public partial class TaskFilterBar : UserControl
{
    public TaskFilterBar()
    {
        InitializeComponent();
        DayCalendar.GotMouseCapture += (_, e) =>
        {
            if (e.OriginalSource is CalendarDayButton or CalendarItem)
                ((UIElement)e.OriginalSource).ReleaseMouseCapture();
        };
        DayPopup.Opened += (_, _) => DayCalendar.DisplayDate = DayCalendar.SelectedDate ?? DateTime.Today;
        DayCalendar.SelectedDatesChanged += (_, _) => DayPopup.IsOpen = false;
        AnyDayButton.Click += (_, _) => DayPopup.IsOpen = false;
        DayPopup.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape)
                return;
            DayPopup.IsOpen = false;
            e.Handled = true;
        };
        IsVisibleChanged += (_, e) =>
        {
            if ((bool)e.NewValue)
                Motion.FadeIn(this);
        };
    }
}
