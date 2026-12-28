using TodoApp.Data;

namespace TodoApp.ViewModels;

public record RecurrenceChoice(Recurrence Value, string Label);

public static class RecurrenceText
{
    public static IReadOnlyList<RecurrenceChoice> Choices { get; } =
    [
        new(Recurrence.None, "Təkrarlanmır"),
        new(Recurrence.Daily, "Hər gün"),
        new(Recurrence.Weekdays, "İş günləri (bazar ertəsi – cümə)"),
        new(Recurrence.Weekly, "Hər həftə, eyni gün"),
        new(Recurrence.Monthly, "Hər ay, eyni tarixdə")
    ];

    public static string Label(Recurrence recurrence, DateTime due) => recurrence switch
    {
        Recurrence.Daily => "Hər gün",
        Recurrence.Weekdays => "İş günləri",
        Recurrence.Weekly => $"Hər həftə, {DueText.DayName(due)}",
        Recurrence.Monthly => "Hər ay, eyni tarixdə",
        _ => ""
    };
}
