using CommunityToolkit.Mvvm.ComponentModel;

namespace TodoApp.Languages;

public class TranslatedName : ObservableObject
{
    private readonly string _key;

    public TranslatedName(string key)
    {
        _key = key;
        Texts.Changed += () => OnPropertyChanged(nameof(Name));
    }

    public string Name => Texts.Get(_key);
}
