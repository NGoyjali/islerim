using System.Globalization;

namespace TodoApp.Languages;

public class Language(string code, string name, string culture, string source, Dictionary<string, string> own)
{
    public string Code { get; } = code;
    public string Name { get; } = name;
    public string Source { get; } = source;
    public Dictionary<string, string> Own { get; } = own;
    public CultureInfo Culture { get; } = CreateCulture(culture);
    public bool IsCustom => Code != Source;

    private static CultureInfo CreateCulture(string name)
    {
        var culture = (CultureInfo)CultureInfo.GetCultureInfo(name).Clone();
        if (culture.Calendar is not GregorianCalendar)
        {
            if (culture.OptionalCalendars.OfType<GregorianCalendar>().FirstOrDefault() is { } calendar)
                culture.DateTimeFormat.Calendar = calendar;
            else
                culture.DateTimeFormat = (DateTimeFormatInfo)CultureInfo.InvariantCulture.DateTimeFormat.Clone();
        }
        if (culture.TwoLetterISOLanguageName == "az")
            culture.DateTimeFormat.ShortestDayNames = culture.DateTimeFormat.AbbreviatedDayNames =
                ["B", "Be", "Ça", "Ç", "Ca", "C", "Ş"];
        else if (culture.DateTimeFormat.ShortestDayNames.Distinct().Count() < 7)
            culture.DateTimeFormat.ShortestDayNames =
                [.. culture.DateTimeFormat.AbbreviatedDayNames.Select(n => n.Length > 2 ? n[..2] : n)];
        return culture;
    }
}
