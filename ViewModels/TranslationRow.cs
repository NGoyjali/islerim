using CommunityToolkit.Mvvm.ComponentModel;
using TodoApp.Languages;

namespace TodoApp.ViewModels;

public partial class TranslationRow : ObservableObject
{
    private readonly string _key;
    private readonly Language _language;
    private readonly string _default;
    private readonly string _placeholders;
    private readonly Action? _edited;

    public TranslationRow(string key, string original, Language language, Action edited)
    {
        _key = key;
        _language = language;
        _default = language.IsCustom ? "" : Texts.Original[key];
        _placeholders = string.Join(" ", Texts.PlaceholdersOf(original));
        Original = original;
        Text = language.Own.GetValueOrDefault(key) ?? _default;
        _edited = edited;
    }

    public string Original { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanReset), nameof(Warning), nameof(HasWarning))]
    public partial string Text { get; set; }

    public bool IsMissing => _language.IsCustom && !_language.Own.ContainsKey(_key);
    public bool CanReset => Text != _default;
    public bool HasWarning => _placeholders.Length > 0 && !string.IsNullOrWhiteSpace(Text) && string.Join(" ", Texts.PlaceholdersOf(Text)) != _placeholders;
    public string Warning => HasWarning ? Texts.Get("language.placeholder").Replace("{0}", _placeholders) : "";

    public void Reset() => Text = _default;

    public void Retranslate() => OnPropertyChanged(nameof(Warning));

    partial void OnTextChanged(string value)
    {
        if (_edited == null)
            return;

        var text = value.Trim();
        if (text.Length == 0 || !_language.IsCustom && text == _default)
            _language.Own.Remove(_key);
        else
            _language.Own[_key] = text;
        _edited();
    }
}
