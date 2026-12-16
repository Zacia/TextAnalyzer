using System.Text;
using System.Text.RegularExpressions;
using TextAnalyzer.Models;
using TextAnalyzer.Services;
using static TextAnalyzer.Services.TextAnalysisService;
using static TextAnalyzer.Services.SearchService;

Console.OutputEncoding = Encoding.UTF8;
int passed = 0;
void Check(string name, bool condition)
{
    if (!condition) throw new Exception("Ошибка: " + name);
    Console.WriteLine($"| {++passed} | {name} | Пройдено |");
}

void Throws<T>(string name, Action action) where T : Exception
{
    try { action(); }
    catch (T) { Check(name, true); return; }
    throw new Exception($"Ожидалось исключение {typeof(T).Name}: {name}");
}

string temp = Directory.CreateTempSubdirectory("TextAnalyzer-").FullName;
try
{
    string samples = Path.Combine(AppContext.BaseDirectory, "Samples");
    var ru = DocumentService.Load(Path.Combine(samples, "Sea.txt"));
    var en = DocumentService.Load(Path.Combine(samples, "Port.txt"));
    Check("Загрузка русского TXT", ru.Content.StartsWith("Море"));
    Check("Загрузка английского TXT", en.Content.StartsWith("The port"));
    string file = Path.Combine(temp, "sample.txt");
    Throws<FileNotFoundException>("Нет файла", () => DocumentService.Load(file));
    Throws<ArgumentException>("Неверное расширение", () => DocumentService.Load("file.csv"));
    File.WriteAllText(file, "");
    Throws<InvalidDataException>("Пустой файл", () => DocumentService.Load(file));
    File.WriteAllText(file, " \t\n");
    Throws<InvalidDataException>("Только пробелы", () => DocumentService.Load(file));
    File.WriteAllBytes(file, new byte[] { 255, 255 });
    Throws<DecoderFallbackException>("Неверная кодировка", () => DocumentService.Load(file));
    File.WriteAllText(file, "Кот", Encoding.UTF8);
    Check("UTF-8 с BOM", DocumentService.Load(file).Content == "Кот");
    using (File.Open(file, FileMode.Open, FileAccess.Read, FileShare.None))
        Throws<IOException>("Файл заблокирован", () => DocumentService.Load(file));

    const string text = "Кот, КОТ... И пёс?!";
    var stats = Analyze(text);
    Check("Символы с пробелами и без", stats.Characters == 19 && stats.NonWhitespace == 16);
    Check("Регистр и пунктуация", stats.Words == 4 && stats.UniqueWords == 3);
    Check("Многоточия и сочетание знаков", stats.Sentences == 2 && Analyze("Да… Нет").Sentences == 2);
    Check("Средние", stats.AverageLength == 2.5 && stats.WordsPerSentence == 2);
    Check("Нет деления на ноль", Analyze("...") == new TextStatistics(3, 3, 0, 0, 0, 0, 0));
    Check("Дефис, апостроф и число", Analyze("кто-то it's 42").Words == 3);
    Check("Частота, порядок и доля", Frequency(text).First() == new WordFrequency("кот", 2, 50));
    var data = new AppData { Documents = new() { ru, en }, TopCount = 3 };
    var stops = new StopWordsService(data);
    stops.Add("ПЁС");
    Check("Отключённый фильтр", Frequency(text, stops.Exclusions()).Count == 3);
    data.FilterEnabled = true;
    Check("Оба фильтра и неизменная доля", Frequency(text, stops.Exclusions()).Single().Percent == 50
        && Frequency("THE и", stops.Exclusions()).Count == 0 && Analyze(text) == stats);
    Throws<ArgumentException>("Дубликат стоп-слова", () => stops.Add("пёс"));
    Throws<ArgumentException>("Неверное стоп-слово", () => stops.Add("два слова"));
    stops.Remove("пёс");
    Check("Удаление стоп-слова", !stops.Exclusions()!.Contains("пёс"));
    stops.Add("порт");

    Check("Целое слово", Find(text + " котик", "кот", SearchMode.Word, false).Count == 2);
    Check("С учётом регистра", Find(text, "Кот", SearchMode.Word, true).Count == 1);
    Check("Фраза и фрагмент", Find(text, "кот, кот", SearchMode.Phrase, false).Fragments.Single().Contains("КОТ"));
    Check("Скобки в запросе", Find(ru.Content, "[м/с]", SearchMode.Phrase, false).Count == 1);
    Check("Регулярное выражение", Find(text, @"\bк\w+", SearchMode.Pattern, false).Count == 2);
    Throws<RegexParseException>("Ошибка шаблона", () => Find(text, "[", SearchMode.Pattern, true));
    Throws<RegexMatchTimeoutException>("Лимит времени", () =>
        Find(new string('a', 5000) + "!", "^(a+)+$", SearchMode.Pattern, true));
    Throws<ArgumentException>("Пустой запрос", () => Find(text, " ", SearchMode.Word, true));
    Check("Сравнение трёх документов", Compare(new() { ru, en, new("t", text) })[2].Stats == stats);
    Throws<ArgumentException>("Мало документов", () => Compare(new() { ru }));

    string path = Path.Combine(temp, "app.json");
    IStorage storage = new StorageService(path);
    Check("Первый запуск", storage.Load().Documents.Count == 0);
    storage.Save(data);
    var restored = new StorageService(path).Load();
    Check("Восстановление документов", restored.Documents.SequenceEqual(data.Documents));
    Check("Восстановление настроек", restored.FilterEnabled && restored.TopCount == 3
        && restored.StopWords.Single() == "порт");
    File.WriteAllText(path, "{bad");
    Throws<InvalidDataException>("Повреждённый JSON", () => storage.Load());
    Check("Оригинал в резервной копии", File.ReadAllText(Directory.GetFiles(temp, "*.bak").Single()) == "{bad");
    File.WriteAllText(path, "{}");
    Throws<InvalidDataException>("Нет обязательных полей", () => storage.Load());
    string report = File.ReadAllText(ReportService.Export(new() { ru }, data, temp));
    Check("Отчёт TXT", report.Contains(ru.Name) && report.Contains("море\t3")
        && report.Contains("включён") && report.Contains("Дата формирования"));
    string comparison = File.ReadAllText(ReportService.Export(data.Documents, data, temp));
    Check("Сравнительный отчёт", comparison.Contains(ru.Name) && comparison.Contains(en.Name)
        && comparison.Contains("Средняя длина слова"));
}
finally
{
    Directory.Delete(temp, true);
}
