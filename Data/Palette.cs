namespace TodoApp.Data;

public record PaletteColor(string Hex, string Name);

public static class Palette
{
    public static IReadOnlyList<PaletteColor> Colors { get; } =
    [
        new("#1F6F5C", "Yaşıl"),
        new("#C2571A", "Narıncı"),
        new("#2F5FA8", "Mavi"),
        new("#A33B5B", "Çəhrayı"),
        new("#8A6A00", "Xardal"),
        new("#5B4A9E", "Bənövşəyi"),
        new("#2B7A8C", "Firuzəyi"),
        new("#6B7280", "Boz")
    ];

    public static IReadOnlyList<PaletteColor> TaskColors { get; } = [new("", "Rəngsiz"), .. Colors];

    public static string Default => Colors[0].Hex;

    public static bool IsKnown(string? hex) => Colors.Any(c => c.Hex == hex);
}
