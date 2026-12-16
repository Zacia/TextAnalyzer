using System.Diagnostics;
using System.Text.RegularExpressions;
using TextAnalyzer.Models;

namespace TextAnalyzer.Services;

public enum SearchMode { Word, Phrase, Pattern }

public static class SearchService
{
    public static SearchResult Find(string text, string query, SearchMode mode, bool matchCase)
    {
        if (string.IsNullOrWhiteSpace(query))
            throw new ArgumentException("Введите поисковый запрос.");
        var options = RegexOptions.CultureInvariant;
        if (!matchCase)
            options |= RegexOptions.IgnoreCase;

        // Слова выделяем тем же способом, что и при подсчёте статистики.
        var regex = mode switch
        {
            SearchMode.Word => TextAnalysisService.Token,
            SearchMode.Phrase => new Regex(Regex.Escape(query), options, TimeSpan.FromSeconds(1)),
            _ => new Regex(query, options, TimeSpan.FromSeconds(1))
        };
        var comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var fragments = new List<string>();
        var timer = Stopwatch.StartNew();
        int count = 0;
        foreach (Match match in regex.Matches(text))
        {
            if (timer.Elapsed.TotalSeconds > 3)
                throw new RegexMatchTimeoutException();
            if (mode == SearchMode.Word && !match.Value.Equals(query, comparison))
                continue;
            count++;
            // Считаем все совпадения, но показываем только первые двадцать.
            if (count <= 20)
            {
                int start = Math.Max(0, match.Index - 24);
                int end = Math.Min(text.Length, match.Index + Math.Min(match.Length, 80) + 24);
                string fragment = text[start..end].Replace('\r', ' ').Replace('\n', ' ');
                fragments.Add($"{match.Index + 1}  {fragment}");
            }
        }
        return new SearchResult(count, fragments);
    }
}
