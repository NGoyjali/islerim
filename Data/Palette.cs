using TodoApp.Languages;

namespace TodoApp.Data;

public class PaletteColor(string hex, string key) : TranslatedName(key)
{
    public string Hex { get; } = hex;
}

public static class Palette
{
    public static IReadOnlyList<PaletteColor> Colors { get; } =
    [
        new("#1F6F5C", "color.green"),
        new("#C2571A", "color.orange"),
        new("#2F5FA8", "color.blue"),
        new("#A33B5B", "color.pink"),
        new("#8A6A00", "color.mustard"),
        new("#5B4A9E", "color.purple"),
        new("#2B7A8C", "color.turquoise"),
        new("#6B7280", "color.gray")
    ];

    public static IReadOnlyList<PaletteColor> TaskColors { get; } = [new("", "color.none"), .. Colors];

    public static string Default => Colors[0].Hex;

    public static bool IsKnown(string? hex) => Colors.Any(c => c.Hex == hex);
}
