namespace TodoApp.Data;

public enum Recurrence
{
    None,
    Daily,
    Weekdays,
    Weekly,
    Monthly
}

public static class RecurrenceDates
{
    public static DateTime Next(DateTime due, Recurrence recurrence, int monthDay, DateTime today)
    {
        var next = due;
        do
            next = Step(next, recurrence, monthDay);
        while (next.Date <= today.Date);
        return next;
    }

    private static DateTime Step(DateTime date, Recurrence recurrence, int monthDay) => recurrence switch
    {
        Recurrence.Daily => date.AddDays(1),
        Recurrence.Weekdays => date.AddDays(date.DayOfWeek switch
        {
            DayOfWeek.Friday => 3,
            DayOfWeek.Saturday => 2,
            _ => 1
        }),
        Recurrence.Weekly => date.AddDays(7),
        Recurrence.Monthly => NextMonth(date, monthDay),
        _ => throw new ArgumentOutOfRangeException(nameof(recurrence))
    };

    private static DateTime NextMonth(DateTime date, int monthDay)
    {
        var month = new DateTime(date.Year, date.Month, 1).AddMonths(1);
        var day = Math.Clamp(monthDay, 1, DateTime.DaysInMonth(month.Year, month.Month));
        return month.AddDays(day - 1) + date.TimeOfDay;
    }
}
