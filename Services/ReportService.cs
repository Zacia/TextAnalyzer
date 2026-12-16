using System.Text;
using TextAnalyzer.Models;

namespace TextAnalyzer.Services;

public static class ReportService
{
    // Таблица на экране и файл отчёта используют одинаковые подписи и округление.
    public static Dictionary<string, string> Metrics(TextStatistics stats) => new()
    {
        ["Символы с пробелами"] = stats.Characters.ToString(),
        ["Без пробельных символов"] = stats.NonWhitespace.ToString(),
        ["Слова"] = stats.Words.ToString(),
        ["Предложения"] = stats.Sentences.ToString(),
        ["Уникальные слова"] = stats.UniqueWords.ToString(),
        ["Средняя длина слова"] = stats.AverageLength.ToString("F2"),
        ["Слов на предложение"] = stats.WordsPerSentence.ToString("F2")
    };

    public static string Export(List<TextDocument> documents, AppData data, string directory)
    {
        if (documents.Count == 0)
            throw new ArgumentException("Нет документов для экспорта.");
        var now = DateTime.Now;
        var report = new StringBuilder();
        bool single = documents.Count == 1;
        report.AppendLine(single ? "Анализ документа" : "Сравнение документов");
        report.AppendLine($"Дата формирования: {now:dd.MM.yyyy HH:mm:ss}");
        var excluded = new StopWordsService(data).Exclusions();
        report.AppendLine("Фильтр стоп-слов для частот: " + (excluded == null ? "выключен" : "включён"));
        if (single)
        {
            var doc = documents[0];
            report.AppendLine($"Документ: {doc.Name}");
            foreach (var item in Metrics(TextAnalysisService.Analyze(doc.Content)))
                report.AppendLine($"{item.Key}: {item.Value}");
            report.AppendLine($"Частые слова (до {data.TopCount}) — количество и доля от всех слов");
            var words = TextAnalysisService.Frequency(doc.Content, excluded);
            if (words.Count == 0)
                report.AppendLine("Нет слов для вывода.");
            foreach (var item in words.Take(data.TopCount))
                report.AppendLine($"{item.Word}\t{item.Count}\t{item.Percent:F2}%");
        }
        else
        {
            var rows = TextAnalysisService.Compare(documents);
            report.AppendLine("Документ\t" + string.Join("\t", Metrics(rows[0].Stats).Keys));
            foreach (var row in rows)
                report.AppendLine(row.Name + "\t" + string.Join("\t", Metrics(row.Stats).Values));
        }

        Directory.CreateDirectory(directory);
        string path = Path.GetFullPath(Path.Combine(directory, $"Report-{now:yyyyMMdd-HHmmss-fffffff}.txt"));
        using var stream = new FileStream(path, FileMode.CreateNew);
        using var writer = new StreamWriter(stream, Encoding.UTF8);
        writer.Write(report);
        return path;
    }
}
