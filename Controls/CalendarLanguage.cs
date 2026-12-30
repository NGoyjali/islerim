using System.Globalization;
using System.Windows.Controls;
using TodoApp.Languages;

namespace TodoApp.Controls;

public static class CalendarLanguage
{
    public static void Prepare(System.Windows.Controls.Calendar calendar)
    {
        CultureInfo.CurrentCulture = Texts.Culture;
        calendar.DisplayMode = CalendarMode.Year;
        calendar.DisplayMode = CalendarMode.Month;
        calendar.DisplayDate = calendar.SelectedDate ?? DateTime.Today;
    }
}
