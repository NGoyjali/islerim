using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using TodoApp.Data;

namespace TodoApp;

public partial class Appearance : ObservableObject
{
    private record Settings(bool IsDark, double Warmth);

    private record Shade(string Key, string Light, string LightWarm, string Dark, string DarkWarm);

    private static readonly Shade[] Shades =
    [
        new("Ink", "#1B2622", "#2B2418", "#E6ECE9", "#E8DCC8"),
        new("Muted", "#5C6963", "#5E523D", "#A3AFA9", "#B0A28C"),
        new("Line", "#DDE2DF", "#D2C29E", "#37423D", "#3F352A"),
        new("FieldLine", "#87938D", "#8A7B5C", "#75827C", "#8A7A64"),
        new("Page", "#F3F5F3", "#E6D8B9", "#1B211E", "#1C1712"),
        new("Surface", "#FFFFFF", "#F2E6CB", "#252D29", "#28211A"),
        new("Hover", "#E9EDEA", "#DFCFAB", "#313B36", "#352C22"),
        new("Accent", "#1F6F5C", "#1F6F5C", "#25806A", "#25806A"),
        new("AccentHover", "#185848", "#185848", "#1F6F5C", "#1F6F5C"),
        new("AccentText", "#185848", "#14493B", "#A5E0CF", "#B5D9BE"),
        new("AccentSoft", "#DFEDE8", "#CBD9B8", "#24463C", "#33412F"),
        new("OnAccent", "#FFFFFF", "#FFFFFF", "#FFFFFF", "#FFFFFF"),
        new("Danger", "#B3352B", "#A83026", "#B3352B", "#B3352B"),
        new("DangerHover", "#8F2820", "#8F2820", "#962B22", "#962B22"),
        new("DangerText", "#B3352B", "#98291F", "#FF9F95", "#FF9F95"),
        new("DangerSoft", "#F8E6E4", "#EBC9B5", "#4A2A27", "#4A2A20"),
        new("Star", "#B87400", "#8A5600", "#F0B13C", "#E8A93C"),
        new("Disabled", "#DDE2DF", "#D6C8A6", "#37423D", "#3F352A"),
        new("Scroll", "#B4BDB8", "#B3A37F", "#56625C", "#655845")
    ];

    private ResourceDictionary? _applied;

    public static Appearance Current { get; } = new();

    private static string FilePath => Path.Combine(TodoDbContext.FolderPath, "gorunus.json");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLight))]
    public partial bool IsDark { get; set; }

    [ObservableProperty]
    public partial double Warmth { get; set; }

    public bool IsLight
    {
        get => !IsDark;
        set => IsDark = !value;
    }

    public void Load()
    {
        try
        {
            if (File.Exists(FilePath) && JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) is { } settings)
            {
                IsDark = settings.IsDark;
                Warmth = Math.Clamp(settings.Warmth, 0, 100);
            }
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            IsDark = false;
            Warmth = 0;
        }
        Apply();
    }

    public void Save()
    {
        Directory.CreateDirectory(TodoDbContext.FolderPath);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(new Settings(IsDark, Warmth)));
    }

    public void ApplyTitleBar(Window window)
    {
        var isDark = IsDark ? 1 : 0;
        DwmSetWindowAttribute(new WindowInteropHelper(window).EnsureHandle(), 20, ref isDark, sizeof(int));
    }

    partial void OnIsDarkChanged(bool value)
    {
        Apply();
        if (Application.Current?.MainWindow is { } window)
            ApplyTitleBar(window);
    }

    partial void OnWarmthChanged(double value) => Apply();

    private void Apply()
    {
        var theme = new ResourceDictionary();
        foreach (var shade in Shades)
        {
            var brush = new SolidColorBrush(IsDark
                ? Mix(shade.Dark, shade.DarkWarm)
                : Mix(shade.Light, shade.LightWarm));
            brush.Freeze();
            theme[shade.Key] = brush;
        }

        var dictionaries = Application.Current.Resources.MergedDictionaries;
        var index = _applied == null ? -1 : dictionaries.IndexOf(_applied);
        if (index < 0)
            dictionaries.Add(theme);
        else
            dictionaries[index] = theme;
        _applied = theme;
    }

    private Color Mix(string from, string to)
    {
        var start = (Color)ColorConverter.ConvertFromString(from);
        var end = (Color)ColorConverter.ConvertFromString(to);
        var part = Warmth / 100;
        return Color.FromRgb(Step(start.R, end.R), Step(start.G, end.G), Step(start.B, end.B));

        byte Step(byte a, byte b) => (byte)Math.Round(a + (b - a) * part);
    }

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
}
