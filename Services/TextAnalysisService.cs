using System.Text.RegularExpressions;
using TextAnalyzer.Models;

namespace TextAnalyzer.Services;

public static class TextAnalysisService
{
    // Соединительные знаки считаем частью слова только между буквами или цифрами.
    public static readonly Regex Token = new(@"[\p{L}\p{Nd}]+(?:[-'’][\p{L}\p{Nd}]+)*");

    public static TextStatistics Analyze(string text)
    {
        var words = Token.Matches(text);
        // Пустые части после многоточия и фрагменты без слов пропускаем.
        int sentences = Regex.Split(text, @"[.!?…]+").Count(part => Token.IsMatch(part));
        int unique = words.Select(m => m.Value.ToLowerInvariant()).Distinct().Count();
        return new TextStatistics(text.Length, text.Count(c => !char.IsWhiteSpace(c)),
            words.Count, sentences, unique,
            words.Count == 0 ? 0 : words.Average(m => m.Length),
            sentences == 0 ? 0 : (double)words.Count / sentences);
    }

    public static List<WordFrequency> Frequency(string text, HashSet<string>? excluded = null)
    {
        var counts = new Dictionary<string, int>();
        var words = Token.Matches(text);
        foreach (Match match in words)
        {
            string word = match.Value.ToLowerInvariant();
            // Знаменатель доли остаётся равным полному числу слов.
            if (excluded?.Contains(word) == true)
                continue;
            counts[word] = counts.GetValueOrDefault(word) + 1;
        }

        return counts.OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new WordFrequency(pair.Key, pair.Value, 100.0 * pair.Value / words.Count))
            .ToList();
    }

    public static List<(string Name, TextStatistics Stats)> Compare(List<TextDocument> documents)
    {
        if (documents.Count < 2)
            throw new ArgumentException("Для сравнения выберите хотя бы два документа.");
        return documents.Select(d => (d.Name, Analyze(d.Content))).ToList();
    }
}
