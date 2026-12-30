using TodoApp.Data;
using TodoApp.Languages;

namespace TodoApp.ViewModels;

public class RecurrenceChoice(Recurrence value, string key) : TranslatedName(key)
{
    public Recurrence Value { get; } = value;
}

public static class RecurrenceText
{
    public static IReadOnlyList<RecurrenceChoice> Choices { get; } =
    [
        new(Recurrence.None, "recurrence.none"),
        new(Recurrence.Daily, "recurrence.daily"),
        new(Recurrence.Weekdays, "recurrence.weekdaysLong"),
        new(Recurrence.Weekly, "recurrence.weeklyLong"),
        new(Recurrence.Monthly, "recurrence.monthly")
    ];

    public static string Label(Recurrence recurrence, DateTime due) => recurrence switch
    {
        Recurrence.Daily => Texts.Get("recurrence.daily"),
        Recurrence.Weekdays => Texts.Get("recurrence.weekdays"),
        Recurrence.Weekly => Texts.Format("recurrence.weekly", DueText.DayName(due)),
        Recurrence.Monthly => Texts.Get("recurrence.monthly"),
        _ => ""
    };
}
