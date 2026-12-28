using System.Globalization;
using System.Text.RegularExpressions;

namespace TodoApp.ViewModels;

public static partial class ClockText
{
    public static (int Hour, int? Minute)? Parse(string text)
    {
        var match = Pattern().Match(text.Trim());
        if (!match.Success)
            return null;

        var hour = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        int? minute = match.Groups[2].Success ? int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture) : null;
        return hour < 24 && minute is null or (>= 0 and < 60) ? (hour, minute) : null;
    }

    [GeneratedRegex(@"^([0-9]{1,2})(?:[:., ]?([0-9]{2}))?$")]
    private static partial Regex Pattern();
}
