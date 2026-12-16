using System.Text.Json.Serialization;

namespace TextAnalyzer.Models;

public class AppData
{
    [JsonRequired]
    public List<TextDocument> Documents { get; set; } = new();
    [JsonRequired]
    public List<string> StopWords { get; set; } = new();
    [JsonRequired]
    public bool FilterEnabled { get; set; }
    [JsonRequired]
    public int TopCount { get; set; } = 10;
}
