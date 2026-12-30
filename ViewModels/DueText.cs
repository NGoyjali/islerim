using TodoApp.Languages;

namespace TodoApp.ViewModels;

public static class DueText
{
    public static string Format(DateTime dueAt, bool hasTime)
    {
        var days = (dueAt.Date - DateTime.Today).Days;
        var date = days switch
        {
            -1 => Texts.Get("day.yesterday"),
            0 => Texts.Get("day.today"),
            1 => Texts.Get("day.tomorrow"),
            _ => dueAt.ToString(dueAt.Year == DateTime.Today.Year ? "d MMMM" : "d MMMM yyyy", Texts.Culture)
        };
        return hasTime ? $"{date}, {dueAt:HH\\:mm}" : date;
    }

    public static string DayTitle(DateTime day)
    {
        var text = Format(day, false);
        var title = char.ToUpper(text[0], Texts.Culture) + text[1..];
        return Math.Abs((day.Date - DateTime.Today).Days) <= 1 ? title : $"{title}, {day.ToString("dddd", Texts.Culture)}";
    }

    public static string DayName(DateTime day) => day.ToString("dddd", Texts.Culture);

    public static string ShortDate(DateTime day) => day.ToString("d MMMM", Texts.Culture);

    public static string FullDay(DateTime day)
    {
        var text = day.ToString("dddd, d MMMM", Texts.Culture);
        return char.ToUpper(text[0], Texts.Culture) + text[1..];
    }

    public static bool IsOverdue(DateTime dueAt, bool hasTime) =>
        hasTime ? dueAt < DateTime.Now : dueAt.Date < DateTime.Today;

    public static string FullDate(DateTime value) => value.ToString("d MMMM yyyy, HH\\:mm", Texts.Culture);
}
