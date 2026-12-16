using System.Text;
using TextAnalyzer.Models;

namespace TextAnalyzer.Services;

public static class DocumentService
{
    public static TextDocument Load(string path)
    {
        if (!string.Equals(Path.GetExtension(path), ".txt", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Выберите файл с расширением .txt.");

        // Строгая декодировка позволяет заметить ошибочную кодировку до анализа.
        string text = new UTF8Encoding(false, true).GetString(File.ReadAllBytes(path));
        if (text.StartsWith('\uFEFF'))
            text = text[1..];
        if (string.IsNullOrWhiteSpace(text))
            throw new InvalidDataException("В файле нет текста.");

        return new TextDocument(Path.GetFileName(path), text);
    }
}
