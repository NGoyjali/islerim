using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;

namespace TodoApp.Languages;

public static partial class Texts
{
    private static Dictionary<string, string> _original = [];
    private static ResourceDictionary? _applied;

    public static ObservableCollection<Language> All { get; } = [];
    public static Language Current { get; private set; } = null!;
    public static CultureInfo Culture => Current.Culture;
    public static IReadOnlyDictionary<string, string> Original => _original;

    public static event Action? Changed;

    public static void Load()
    {
        All.Clear();
        foreach (var language in LanguageFiles.ReadAll())
            All.Add(language);
        var choice = LanguageFiles.ReadChoice();
        Apply(All.FirstOrDefault(l => l.Code == choice) ?? All[0]);
    }

    public static string Get(string key) => Current.Own.GetValueOrDefault(key) ?? _original[key];

    public static string Format(string key, params object[] values) => Fill(Get(key), values);

    public static void Use(Language language)
    {
        LanguageFiles.SaveChoice(language);
        Apply(language);
    }

    public static Language Add(string name, string? culture)
    {
        var language = LanguageFiles.Create(name, culture ?? Culture.Name, Current.Source);
        LanguageFiles.Save(language);
        All.Add(language);
        return language;
    }

    public static void Delete(Language language)
    {
        LanguageFiles.Delete(language);
        if (Current == language)
            Use(All.First(l => l.Code == language.Source));
        All.Remove(language);
    }

    public static void SaveCurrent()
    {
        LanguageFiles.Save(Current);
        Apply(Current);
    }

    public static IEnumerable<string> PlaceholdersOf(string text) =>
        Placeholder().Matches(text).Select(m => m.Value).Distinct().Order();

    private static void Apply(Language language)
    {
        Current = language;
        _original = LanguageFiles.ReadBuiltIn(language.Source);
        CultureInfo.CurrentCulture = Culture;
        CultureInfo.DefaultThreadCurrentCulture = Culture;

        var texts = new ResourceDictionary();
        foreach (var key in _original.Keys)
            texts[$"T.{key}"] = Get(key);
        var dictionaries = Application.Current.Resources.MergedDictionaries;
        var index = _applied == null ? -1 : dictionaries.IndexOf(_applied);
        if (index < 0)
            dictionaries.Add(texts);
        else
            dictionaries[index] = texts;
        _applied = texts;
        Changed?.Invoke();
    }

    private static string Fill(string text, object[] values) =>
        Placeholder().Replace(text, m => int.Parse(m.Groups[1].ValueSpan, CultureInfo.InvariantCulture) is var index && index < values.Length
            ? values[index].ToString() ?? ""
            : m.Value);

    [GeneratedRegex(@"\{([0-9])\}")]
    private static partial Regex Placeholder();
}
