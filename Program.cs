using System.Globalization;
using System.Text;
using TextAnalyzer.Models;
using TextAnalyzer.Services;
using TextAnalyzer.UI;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;
CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");

if (Console.IsInputRedirected || Console.IsOutputRedirected)
{
    Console.WriteLine("Для меню запустите программу в интерактивном терминале.");
    return;
}

IStorage storage = new StorageService(Path.Combine("data", "app.json"));
AppData data;
try
{
    data = storage.Load();
}
catch (InvalidDataException error)
{
    Console.WriteLine(error.Message);
    Console.WriteLine("Enter — начать с пустым списком");
    Console.ReadLine();
    data = new AppData();
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException)
{
    Console.WriteLine("Не удалось открыть хранилище. Проверьте права на папку data.");
    return;
}

new ConsoleMenu(data, storage).Run();
