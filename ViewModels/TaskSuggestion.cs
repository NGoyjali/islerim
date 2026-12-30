using System.Globalization;
using System.Text.RegularExpressions;

namespace TodoApp.ViewModels;

public sealed partial record TaskSuggestion(string Title, DateTime Due, bool HasTime)
{
    public string Label => $"{DueText.Format(Due, HasTime)} · {Title}";

    private const string Day = @"(?<day>birigün|birigun|sabah|bu gün|bu gun|today|tomorrow|day after tomorrow|сегодня|завтра|послезавтра)";
    private const string Timed = Day + @"\s+(?:(?:saat|at|в)\s+)?(?<time>[0-9]{1,2}:[0-9]{2})";
    private const RegexOptions Flags = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    [GeneratedRegex(@"(?<!\S)" + Day + @"(?!\S)", Flags)]
    private static partial Regex Days();

    [GeneratedRegex(@"(?<!\S)" + Timed + @"(?!\S)", Flags)]
    private static partial Regex WithTime();

    [GeneratedRegex(@"^(?:saat|at|в|am|pm)(?!\S)|[0-9]+:[0-9]+|^[0-9]", Flags)]
    private static partial Regex OtherTime();

    public static TaskSuggestion? Parse(string input, DateTime today)
    {
        var text = input.Trim();
        var days = Days().Matches(text);
        if (days.Count != 1)
            return null;

        var timed = WithTime().Match(text);
        var match = timed.Success ? timed : days[0];
        if (match.Index != 0 && match.Index + match.Length != text.Length)
            return null;

        var title = text.Remove(match.Index, match.Length).Trim();
        if (title.Length == 0 || OtherTime().IsMatch(title))
            return null;

        var offset = match.Groups["day"].Value.ToLowerInvariant() switch
        {
            "sabah" or "tomorrow" or "завтра" => 1,
            "birigün" or "birigun" or "day after tomorrow" or "послезавтра" => 2,
            _ => 0
        };
        var due = today.Date.AddDays(offset);
        if (timed.Success)
        {
            if (!TimeOnly.TryParseExact(match.Groups["time"].Value, "H:mm", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var time))
                return null;
            due += time.ToTimeSpan();
        }
        return new TaskSuggestion(title, due, timed.Success);
    }
}
