using System.Globalization;

namespace TodoApp.ViewModels;

public static class SearchText
{
    private static readonly CultureInfo Azerbaijani = CultureInfo.GetCultureInfo("az-Latn-AZ");

    public static string[] ToWords(string text) =>
        Simplify(text).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    public static bool Matches(string text, string[] words)
    {
        var simple = Simplify(text);
        return words.All(simple.Contains);
    }

    private static string Simplify(string text) => string.Create(text.Length, text, (result, source) =>
    {
        for (var i = 0; i < source.Length; i++)
        {
            result[i] = char.ToLower(source[i], Azerbaijani) switch
            {
                'ə' => 'e',
                'ı' => 'i',
                'ö' => 'o',
                'ü' => 'u',
                'ş' => 's',
                'ç' => 'c',
                'ğ' => 'g',
                'ё' => 'е',
                var letter => letter
            };
        }
    });
}
