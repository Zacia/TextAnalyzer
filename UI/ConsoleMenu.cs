using Spectre.Console;
using TextAnalyzer.Models;
using TextAnalyzer.Services;

namespace TextAnalyzer.UI;

public class ConsoleMenu
{
    private readonly AppData data;
    private readonly IStorage storage;
    private readonly StopWordsService stopWords;
    private List<TextDocument> Documents => data.Documents;

    public ConsoleMenu(AppData data, IStorage storage)
    {
        this.data = data;
        this.storage = storage;
        stopWords = new StopWordsService(data);
    }

    private static int Choose(string title, params string[] labels)
    {
        // Выбор по индексу различает файлы с одинаковым именем.
        return AnsiConsole.Prompt(new SelectionPrompt<int>().Title(title)
            .MoreChoicesText("[grey]↑ ↓  Другие варианты[/]")
            .UseConverter(i => Markup.Escape(labels[i]))
            .AddChoices(Enumerable.Range(0, labels.Length)));
    }

    private static string Read(string label)
    {
        AnsiConsole.Markup($"[cyan]{label}[/] ");
        return Console.ReadLine()?.Trim() ?? "";
    }

    private static void Pause()
    {
        AnsiConsole.MarkupLine("\n[grey]Enter — в главное меню[/]");
        Console.ReadLine();
    }

    public void Run()
    {
        string[] actions = { "Загрузить документ", "Список документов", "Анализ документа",
            "Частотный анализ", "Поиск слов и фраз", "Сравнение документов",
            "Управление стоп-словами", "Экспорт результатов", "Выход" };
        while (true)
        {
            AnsiConsole.Clear();
            string filter = data.FilterEnabled ? "включён" : "выключен";
            AnsiConsole.Write(new Panel($"Документов: [cyan]{Documents.Count}[/]    Фильтр стоп-слов: [cyan]{filter}[/]")
                .Header("[bold cyan] TextAnalyzer • Анализ текста [/]").RoundedBorder());
            int choice = Choose("[grey]↑ ↓  Выбор    Enter  Открыть[/]", actions);
            if (choice == 8)
                return;
            AnsiConsole.Clear();
            AnsiConsole.Write(new Rule($"[cyan]{actions[choice]}[/]"));
            try
            {
                switch (choice)
                {
                    case 0: Load(); break;
                    case 1: ListDocuments(); break;
                    case 2: Analyze(); break;
                    case 3: Frequency(); break;
                    case 4: Search(); break;
                    case 5: Compare(); break;
                    case 6: ManageWords(); break;
                    case 7: Export(); break;
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException
                or InvalidDataException or ArgumentException or System.Text.RegularExpressions.RegexMatchTimeoutException
                or NotSupportedException)
            {
                string message = error switch
                {
                    FileNotFoundException or DirectoryNotFoundException => "Файл или папка не найдены.",
                    UnauthorizedAccessException => "Нет прав доступа.",
                    System.Text.DecoderFallbackException => "Проверьте кодировку файла. Требуется UTF-8.",
                    System.Text.RegularExpressions.RegexParseException => "Некорректное регулярное выражение.",
                    System.Text.RegularExpressions.RegexMatchTimeoutException => "Время поиска истекло. Упростите запрос.",
                    IOException => "Не удалось прочитать или записать файл. Проверьте путь и доступ.",
                    NotSupportedException => "Недопустимый формат пути.",
                    ArgumentException when error.GetType() != typeof(ArgumentException) => "Проверьте введённые данные.",
                    _ => error.Message
                };
                AnsiConsole.MarkupLine("[red]Ошибка:[/] " + Markup.Escape(message));
            }
            Pause();
        }
    }

    private void Save()
    {
        try
        {
            storage.Save(data);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            AnsiConsole.MarkupLine("[red]Изменения остались только в памяти. Проверьте доступ к папке data.[/]");
            return;
        }
        AnsiConsole.MarkupLine("[green]Изменения сохранены.[/]");
    }

    private void Load()
    {
        string path = Read("Путь к TXT (пустая строка — назад):").Trim('"');
        if (path.Length == 0) return;
        var doc = DocumentService.Load(path);
        Documents.Add(doc);
        AnsiConsole.WriteLine($"Загружен {doc.Name} • {doc.Content.Length} симв.");
        Save();
    }

    private void ListDocuments()
    {
        if (Documents.Count == 0)
        {
            AnsiConsole.WriteLine("Список пуст.");
            return;
        }
        var table = new Table().RoundedBorder().AddColumns("№", "Документ", "Символы");
        for (int i = 0; i < Documents.Count; i++)
            table.AddRow($"{i + 1}", Markup.Escape(Documents[i].Name), $"{Documents[i].Content.Length}");
        AnsiConsole.Write(table);
        if (Choose("Действие", "Назад", "Удалить из списка") != 1) return;
        var doc = SelectOne();
        if (doc != null && Choose("Удалить только из списка?", "Нет", "Да") == 1)
        {
            Documents.Remove(doc);
            Save();
        }
    }

    private string[] Names() => Documents.Select((d, i) => $"{i + 1}. {d.Name}").ToArray();

    private TextDocument? SelectOne()
    {
        if (Documents.Count == 0)
            throw new ArgumentException("Сначала загрузите документ.");
        int index = Choose("Выберите документ", Names().Append("Назад").ToArray());
        if (index == Documents.Count) return null;
        AnsiConsole.WriteLine(Documents[index].Name);
        return Documents[index];
    }

    private List<TextDocument> SelectMany()
    {
        if (Documents.Count < 2)
            throw new ArgumentException("Загрузите хотя бы два документа.");
        var names = Names();
        var indices = AnsiConsole.Prompt(new MultiSelectionPrompt<int>().NotRequired()
            .Title("Выберите документы")
            .InstructionsText("[grey]Пробел — отметить, Enter — готово, без отметок — назад[/]")
            .MoreChoicesText("[grey]↑ ↓  Другие документы[/]")
            .UseConverter(i => Markup.Escape(names[i]))
            .AddChoices(Enumerable.Range(0, names.Length)));
        if (indices.Count == 1)
            throw new ArgumentException("Отметьте хотя бы два документа.");
        return indices.Select(i => Documents[i]).ToList();
    }

    private void Analyze()
    {
        var doc = SelectOne();
        if (doc == null) return;
        var table = new Table().RoundedBorder().AddColumns("Показатель", "Значение");
        foreach (var item in ReportService.Metrics(TextAnalysisService.Analyze(doc.Content)))
            table.AddRow(item.Key, $"[cyan]{item.Value}[/]");
        AnsiConsole.Write(table);
    }

    private void Frequency()
    {
        var doc = SelectOne();
        if (doc == null) return;
        string input = Read($"Сколько слов показать? Enter — {data.TopCount}:");
        if (input.Length > 0)
        {
            if (!int.TryParse(input, out int limit) || limit < 1)
                throw new ArgumentException("Нужно целое положительное число.");
            data.TopCount = limit;
            Save();
        }
        var words = TextAnalysisService.Frequency(doc.Content, stopWords.Exclusions());
        AnsiConsole.WriteLine(data.FilterEnabled ? "Стоп-слова исключены." : "Все слова.");
        if (words.Count == 0)
        {
            AnsiConsole.WriteLine("Нет слов для вывода.");
            return;
        }
        var table = new Table().RoundedBorder().AddColumns("Слово", "Количество", "Доля от всех слов");
        foreach (var item in words.Take(data.TopCount))
            table.AddRow(item.Word, $"[cyan]{item.Count}[/]", $"{item.Percent:F2}%");
        AnsiConsole.Write(table);
    }

    private void Search()
    {
        var doc = SelectOne();
        if (doc == null) return;
        int mode = Choose("Режим", "Целое слово", "Фраза", "Регулярное выражение", "Назад");
        if (mode == 3) return;
        bool matchCase = Choose("Учитывать регистр?", "Нет", "Да") == 1;
        string query = Read("Запрос:");
        if (mode == 0 && TextAnalysisService.Token.Match(query).Length != query.Length)
            throw new ArgumentException("Для нескольких слов выберите режим «Фраза».");
        var result = SearchService.Find(doc.Content, query, (SearchMode)mode, matchCase);
        AnsiConsole.MarkupLine($"[cyan]Совпадений: {result.Count}[/]");
        if (result.Count > 0)
            AnsiConsole.WriteLine("Позиция и контекст (до 20 совпадений)");
        foreach (string fragment in result.Fragments)
            AnsiConsole.WriteLine(fragment);
    }

    private void Compare()
    {
        var docs = SelectMany();
        if (docs.Count == 0) return;
        var rows = TextAnalysisService.Compare(docs);
        var table = new Table().RoundedBorder().AddColumn("Показатель");
        foreach (var row in rows)
            table.AddColumn("[cyan]" + Markup.Escape(row.Name) + "[/]");
        var columns = rows.Select(r => ReportService.Metrics(r.Stats)).ToList();
        foreach (string key in columns[0].Keys)
            table.AddRow(new[] { key }.Concat(columns.Select(c => c[key])).ToArray());
        AnsiConsole.Write(table);
    }

    private void ManageWords()
    {
        AnsiConsole.WriteLine("Встроенные: " + StopWordsService.BuiltIn);
        AnsiConsole.WriteLine("Пользовательские: " + string.Join(", ", data.StopWords));
        int action = Choose("Действие", data.FilterEnabled ? "Отключить фильтр" : "Включить фильтр",
            "Добавить слово", "Удалить своё слово", "Назад");
        switch (action)
        {
            case 0: data.FilterEnabled = !data.FilterEnabled; break;
            case 1: stopWords.Add(Read("Новое слово:")); break;
            case 2:
                int i = Choose("Удалить", data.StopWords.Append("Назад").ToArray());
                if (i == data.StopWords.Count) return;
                stopWords.Remove(data.StopWords[i]);
                break;
            default: return;
        }
        Save();
    }

    private void Export()
    {
        int choice = Choose("Вид отчёта", "Один документ", "Сравнение", "Назад");
        if (choice == 2) return;
        var docs = new List<TextDocument>();
        if (choice == 0)
        {
            var doc = SelectOne();
            if (doc == null) return;
            docs.Add(doc);
        }
        else docs = SelectMany();
        if (docs.Count == 0) return;
        string path = ReportService.Export(docs, data, "reports");
        AnsiConsole.MarkupLine("[green]Отчёт сохранён[/]");
        AnsiConsole.WriteLine(path);
    }
}
