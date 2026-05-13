using System.Windows.Media;

namespace LogViewer.Models;

public class LogLine
{
    private string? _logLevel;
    private Brush? _foregroundBrush;

    public int LineNumber { get; init; }
    public string Text { get; init; } = "";

    public string LogLevel => _logLevel ??= DetectLogLevel(Text);

    public Brush ForegroundBrush => _foregroundBrush ??= LogLevel switch
    {
        "ERROR" => new SolidColorBrush(Color.FromRgb(0xC6, 0x28, 0x28)), // Dark red
        "WARN" => new SolidColorBrush(Color.FromRgb(0xE6, 0x5C, 0x00)), // Dark orange
        "DEBUG" => new SolidColorBrush(Color.FromRgb(0x75, 0x75, 0x75)), // Gray
        _ => new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33))       // Default dark
    };

    public override bool Equals(object? obj) => obj is LogLine other && other.LineNumber == LineNumber;
    public override int GetHashCode() => LineNumber;

    private static string DetectLogLevel(string text)
    {
        if (text.Contains("ERROR", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("FATAL", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("EXCEPTION", StringComparison.OrdinalIgnoreCase))
            return "ERROR";

        if (text.Contains("WARN", StringComparison.OrdinalIgnoreCase))
            return "WARN";

        if (text.Contains("DEBUG", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("TRACE", StringComparison.OrdinalIgnoreCase))
            return "DEBUG";

        return "INFO";
    }
}
