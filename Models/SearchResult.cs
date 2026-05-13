namespace LogViewer.Models;

public class SearchResult
{
    public long LineNumber { get; init; }
    public long Offset { get; init; }
    public string Text { get; init; } = "";
    public string FullText { get; init; } = "";
}
