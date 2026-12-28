using System.Globalization;

namespace TodoApp.ViewModels;

public static class DueText
{
    private static readonly CultureInfo Azerbaijani = CultureInfo.GetCultureInfo("az-Latn-AZ");

    public static string Format(DateTime dueAt, bool hasTime)
    {
        var days = (dueAt.Date - DateTime.Today).Days;
        var date = days switch
        {
            -1 => "dünən",
            0 => "bu gün",
            1 => "sabah",
            _ => dueAt.ToString(dueAt.Year == DateTime.Today.Year ? "d MMMM" : "d MMMM yyyy", Azerbaijani)
        };
        return hasTime ? $"{date}, {dueAt:HH\\:mm}" : date;
    }

    public static string DayTitle(DateTime day)
    {
        var text = Format(day, false);
        var title = char.ToUpper(text[0], Azerbaijani) + text[1..];
        return Math.Abs((day.Date - DateTime.Today).Days) <= 1 ? title : $"{title}, {day.ToString("dddd", Azerbaijani)}";
    }

    public static string DayName(DateTime day) => day.ToString("dddd", Azerbaijani);

    public static string ShortDate(DateTime day) => day.ToString("d MMMM", Azerbaijani);

    public static string FullDay(DateTime day)
    {
        var text = day.ToString("dddd, d MMMM", Azerbaijani);
        return char.ToUpper(text[0], Azerbaijani) + text[1..];
    }

    public static bool IsOverdue(DateTime dueAt, bool hasTime) =>
        hasTime ? dueAt < DateTime.Now : dueAt.Date < DateTime.Today;

    public static string FullDate(DateTime value) => value.ToString("d MMMM yyyy, HH:mm", Azerbaijani);
}
