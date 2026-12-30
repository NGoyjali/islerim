using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoApp.Languages;

namespace TodoApp.ViewModels;

public partial class LanguagesViewModel : ObservableObject
{
    private readonly List<TranslationRow> _all = [];
    private int _saveNumber;
    private bool _isDirty;

    public ObservableCollection<Language> Items => Texts.All;

    public Language Current
    {
        get => Texts.Current;
        set
        {
            if (value == null || value == Texts.Current)
                return;

            Flush();
            Texts.Use(value);
            AfterSwitch();
        }
    }

    public bool IsCustom => Current.IsCustom;
    public string PageHint => Texts.Get(IsCustom ? "language.pageHintNew" : "language.pageHint");
    public string MissingLabel => Texts.Format("language.missing", _all.Count(r => r.IsMissing));

    [ObservableProperty]
    public partial IReadOnlyList<TranslationRow> Rows { get; private set; } = [];

    [ObservableProperty]
    public partial string Search { get; set; } = "";

    [ObservableProperty]
    public partial bool OnlyMissing { get; set; }

    [ObservableProperty]
    public partial string EmptyText { get; private set; } = "";

    public void Open()
    {
        Close();
        var language = Current;
        var source = language.IsCustom || language.Code == "az" ? Texts.Original : LanguageFiles.ReadBuiltIn("az");
        _all.AddRange(Texts.Original.Keys.Select(key => new TranslationRow(key, source[key], language, OnEdited)));
        ApplyFilter();
    }

    public void Close()
    {
        Flush();
        _all.Clear();
        Rows = [];
        EmptyText = "";
        Search = "";
        OnlyMissing = false;
    }

    public void Add(string name, string? culture)
    {
        Current = Items.FirstOrDefault(l => l.Name.Equals(name, StringComparison.CurrentCultureIgnoreCase))
            ?? Texts.Add(name, culture);
    }

    public void Delete(Language language)
    {
        Flush();
        Texts.Delete(language);
        AfterSwitch();
    }

    public void Flush()
    {
        if (!_isDirty)
            return;

        _isDirty = false;
        Texts.SaveCurrent();
        Retranslate();
    }

    private void AfterSwitch()
    {
        if (_all.Count > 0)
            Open();
        OnPropertyChanged(nameof(Current));
        OnPropertyChanged(nameof(IsCustom));
        Retranslate();
    }

    private void Retranslate()
    {
        OnPropertyChanged(nameof(PageHint));
        OnPropertyChanged(nameof(MissingLabel));
        if (EmptyText.Length > 0)
            EmptyText = Texts.Get("language.noRows");
        foreach (var row in _all)
            row.Retranslate();
    }

    private async void OnEdited()
    {
        _isDirty = true;
        var number = ++_saveNumber;
        await Task.Delay(700);
        if (number == _saveNumber)
            Flush();
    }

    private void ApplyFilter()
    {
        var words = SearchText.ToWords(Search);
        Rows = _all
            .Where(r => (!OnlyMissing || r.IsMissing) && SearchText.Matches($"{r.Original}\n{r.Text}", words))
            .ToList();
        EmptyText = Rows.Count == 0 && _all.Count > 0 ? Texts.Get("language.noRows") : "";
        OnPropertyChanged(nameof(MissingLabel));
    }

    partial void OnSearchChanged(string value) => ApplyFilter();

    partial void OnOnlyMissingChanged(bool value) => ApplyFilter();

    [RelayCommand]
    private static void Reset(TranslationRow row) => row.Reset();
}
