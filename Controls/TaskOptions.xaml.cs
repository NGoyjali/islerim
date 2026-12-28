using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using TodoApp.ViewModels;

namespace TodoApp.Controls;

public partial class TaskOptions : UserControl
{
    public TaskOptions()
    {
        InitializeComponent();
        DueCalendar.GotMouseCapture += (_, e) =>
        {
            if (e.OriginalSource is CalendarDayButton or CalendarItem)
                ((UIElement)e.OriginalSource).ReleaseMouseCapture();
        };
        DuePopup.Opened += (_, _) => DueCalendar.DisplayDate = DueCalendar.SelectedDate ?? DateTime.Today;
        DuePopup.Closed += (_, _) => NormalizeTime();
        TimeBox.LostKeyboardFocus += (_, _) => NormalizeTime();
        TodayButton.Click += (_, _) => DueCalendar.SelectedDate = DueCalendar.DisplayDate = DateTime.Today;
        TomorrowButton.Click += (_, _) => DueCalendar.SelectedDate = DueCalendar.DisplayDate = DateTime.Today.AddDays(1);
        RepeatPopup.Opened += (_, _) =>
        {
            RepeatBox.Focus();
            RepeatBox.SelectAll();
        };

        RecurrenceList.PreviewMouseLeftButtonUp += (_, _) => Dispatcher.BeginInvoke(() => RecurrencePopup.IsOpen = false);
        CloseWithKeys(DuePopup, DoneButton);
        CloseWithKeys(RepeatPopup, RepeatDoneButton);
    }

    private void NormalizeTime() => (DataContext as TaskDraft)?.NormalizeTime();

    private static void CloseWithKeys(Popup popup, Button closeButton)
    {
        closeButton.Click += (_, _) => popup.IsOpen = false;
        popup.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape && !(e.Key == Key.Enter && e.OriginalSource is TextBox))
                return;
            popup.IsOpen = false;
            e.Handled = true;
        };
    }
}
