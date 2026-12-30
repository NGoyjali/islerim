using System.Globalization;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using TodoApp.Data;

namespace TodoApp.Languages;

public static class LanguageFiles
{
    private record Content(string? Name, string? Culture, string? Source, Dictionary<string, string?>? Texts);

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly (string Code, string Name, string Culture)[] BuiltIn =
    [
        ("az", "Azərbaycanca", "az-Latn-AZ"),
        ("en", "English", "en-GB"),
        ("ru", "Русский", "ru-RU")
    ];

    private static string Folder => Path.Combine(TodoDbContext.FolderPath, "diller");
    private static string ChoicePath => Path.Combine(Folder, "secim.txt");

    public static Dictionary<string, string> ReadBuiltIn(string code)
    {
        using var stream = typeof(LanguageFiles).Assembly.GetManifestResourceStream($"Languages.{code}.json")!;
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream)!;
    }

    public static List<Language> ReadAll()
    {
        var languages = BuiltIn
            .Select(b => new Language(b.Code, b.Name, b.Culture, b.Code, TextsOf(TryRead(PathOf(b.Code)))))
            .ToList();
        try
        {
            if (Directory.Exists(Folder))
                languages.AddRange(Directory.GetFiles(Folder, "yeni-*.json").Select(ReadCustom).OfType<Language>().OrderBy(l => l.Name));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return languages;
        }
        return languages;
    }

    public static Language Create(string name, string culture, string source) =>
        new($"yeni-{Guid.NewGuid():N}", name, culture, source, []);

    public static void Save(Language language)
    {
        var path = PathOf(language.Code);
        if (!language.IsCustom && language.Own.Count == 0)
        {
            File.Delete(path);
            return;
        }

        var texts = language.Own.ToDictionary(t => t.Key, t => (string?)t.Value);
        Write(path, JsonSerializer.Serialize(new Content(language.Name, language.Culture.Name, language.Source, texts), Options));
    }

    public static void Delete(Language language) => File.Delete(PathOf(language.Code));

    public static string ReadChoice()
    {
        try
        {
            return File.Exists(ChoicePath) ? File.ReadAllText(ChoicePath).Trim() : "";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "";
        }
    }

    public static void SaveChoice(Language language) => Write(ChoicePath, language.Code);

    private static string PathOf(string code) => Path.Combine(Folder, $"{code}.json");

    private static void Write(string path, string text)
    {
        Directory.CreateDirectory(Folder);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, text);
        File.Move(temporary, path, true);
    }

    private static Language? ReadCustom(string path)
    {
        if (TryRead(path) is not { } content || string.IsNullOrWhiteSpace(content.Name))
            return null;

        var source = BuiltIn.FirstOrDefault(b => b.Code == content.Source, BuiltIn[0]);
        var code = Path.GetFileNameWithoutExtension(path);
        try
        {
            return new Language(code, content.Name, content.Culture ?? source.Culture, source.Code, TextsOf(content));
        }
        catch (CultureNotFoundException)
        {
            return new Language(code, content.Name, source.Culture, source.Code, TextsOf(content));
        }
    }

    private static Dictionary<string, string> TextsOf(Content? content) =>
        content?.Texts?.Where(t => !string.IsNullOrWhiteSpace(t.Value)).ToDictionary(t => t.Key, t => t.Value!) ?? [];

    private static Content? TryRead(string path)
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<Content>(File.ReadAllText(path)) : null;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
