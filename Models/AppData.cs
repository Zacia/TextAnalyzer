namespace TextAnalyzer.Models;

public class AppData
{
    public List<TextDocument> Documents { get; set; } = new();
    public List<string> StopWords { get; set; } = new();
    public bool FilterEnabled { get; set; }
    public int TopCount { get; set; } = 10;
}
