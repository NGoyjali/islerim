using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using TodoApp.Languages;

namespace TodoApp.ViewModels;

public record KnownLanguage(string Culture, string Name, string LocalName);

public partial class LanguagePicker : ObservableObject
{
    private readonly TaskDraft _draft;
    private readonly List<KnownLanguage> _all;
    private bool _isPicking;

    public LanguagePicker(TaskDraft draft)
    {
        _draft = draft;
        _all = ReadAll();
        Items = _all;
        draft.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TaskDraft.Title) && !_isPicking)
                Filter();
        };
    }

    [ObservableProperty]
    public partial IReadOnlyList<KnownLanguage> Items { get; private set; }

    [ObservableProperty]
    public partial KnownLanguage? Selected { get; set; }

    public string? Culture =>
        _all.Where(l => _draft.Title.Trim().StartsWith(l.Name, StringComparison.CurrentCultureIgnoreCase)).MaxBy(l => l.Name.Length)?.Culture;

    partial void OnSelectedChanged(KnownLanguage? value)
    {
        if (value == null)
            return;

        _isPicking = true;
        _draft.Title = value.Name;
        _isPicking = false;
    }

    private void Filter()
    {
        var words = SearchText.ToWords(_draft.Title);
        Selected = null;
        Items = _all.Where(l => SearchText.Matches($"{l.Name}\n{l.LocalName}", words)).ToList();
    }

    private static List<KnownLanguage> ReadAll()
    {
        var used = Texts.All.Where(l => !l.IsCustom).Select(l => l.Code).ToHashSet();
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = Texts.Culture;
        try
        {
            return CultureInfo.GetCultures(CultureTypes.NeutralCultures)
                .Where(c => c.Name.Length > 0 && !c.Name.Contains('-') && !used.Contains(c.Name))
                .Select(c => new KnownLanguage(c.Name, c.TextInfo.ToUpper(c.NativeName[..1]) + c.NativeName[1..], c.DisplayName))
                .OrderBy(l => l.LocalName, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
