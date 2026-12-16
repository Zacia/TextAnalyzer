namespace TextAnalyzer.Models;

public record TextStatistics(int Characters, int NonWhitespace, int Words,
    int Sentences, int UniqueWords, double AverageLength, double WordsPerSentence);
