using System.Text;
using System.Text.RegularExpressions;

namespace Backend.Application.Search;

public static class SearchNormalizer
{
    private const string Latin = "qwertyuiop[]asdfghjkl;'zxcvbnm,.";
    private const string Cyrillic = "йцукенгшщзхъфывапролджэячсмитьбю";

    public static SearchQuery? Normalize(string input)
    {
        var original = Regex.Replace(input.Normalize(NormalizationForm.FormKC).Trim(), @"\s+", " ");
        var text = original.ToLowerInvariant().Replace('ё', 'е');
        var terms = Regex.Matches(text, @"c\+\+|c#|[\p{L}\p{N}]+(?:\.[\p{L}\p{N}]+)*")
            .Select(match => match.Value).ToArray();
        if (terms.Length == 0) return null;

        var technical = terms.Any(term => term.Contains('.') || term.Contains('#') || term.Contains('+'));
        var fuzzy = !technical && terms.All(term => term.Length >= 3 && term.All(char.IsLetter))
            && terms.Any(term => term.Length >= 5);
        var alternate = technical || original.All(c => !char.IsLower(c)) ? null : SwapLayout(text);
        return new SearchQuery(text, terms, alternate, fuzzy);
    }

    private static string? SwapLayout(string text)
    {
        if (text.Count(char.IsLetter) < 4) return null;
        var (source, target) = text.Any(c => c >= 'а' && c <= 'я')
            ? (Cyrillic, Latin) : (Latin, Cyrillic);
        if (text.Any(c => c != ' ' && !source.Contains(c))) return null;

        var mapped = new string(text.Select(c => c == ' ' ? c : target[source.IndexOf(c)]).ToArray());
        return mapped.All(c => char.IsLetter(c) || c == ' ') ? mapped : null;
    }
}
