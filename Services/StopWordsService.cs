using TextAnalyzer.Models;

namespace TextAnalyzer.Services;

public class StopWordsService
{
    private readonly AppData data;
    public const string BuiltIn = "и в во на не я мы ты он она они вы а но по из у к о от за это что с со как для " +
        "a an the and or but is are was were to of in on for by with at from it i you he she we they";

    public StopWordsService(AppData data)
    {
        this.data = data;
    }

    public HashSet<string>? Exclusions()
    {
        if (!data.FilterEnabled)
            return null;
        return BuiltIn.Split(' ').Concat(data.StopWords).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public void Add(string word)
    {
        word = word.Trim().ToLowerInvariant();
        if (word.Length == 0 || TextAnalysisService.Token.Match(word).Length != word.Length)
            throw new ArgumentException("Введите одно слово без внешней пунктуации.");
        if (BuiltIn.Split(' ').Contains(word) || data.StopWords.Contains(word))
            throw new ArgumentException("Это слово уже есть в списке.");
        data.StopWords.Add(word);
    }

    public void Remove(string word) => data.StopWords.Remove(word);
}
