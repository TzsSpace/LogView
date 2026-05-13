using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace LogViewer.Controls;

/// <summary>
/// TextBlock that highlights portions of text matching a search pattern.
/// </summary>
public class HighlightTextBlock : TextBlock
{
    public static readonly DependencyProperty HighlightPatternProperty =
        DependencyProperty.Register(nameof(HighlightPattern), typeof(string), typeof(HighlightTextBlock),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnAnyChanged));

    public static readonly DependencyProperty UseRegexProperty =
        DependencyProperty.Register(nameof(UseRegex), typeof(bool), typeof(HighlightTextBlock),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, OnAnyChanged));

    public static readonly DependencyProperty CaseSensitiveProperty =
        DependencyProperty.Register(nameof(CaseSensitive), typeof(bool), typeof(HighlightTextBlock),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, OnAnyChanged));

    private static readonly Brush HighlightBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xF1, 0x76)); // Yellow
    private static readonly Brush HighlightTextBrush = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); // Dark text on highlight

    public string HighlightPattern
    {
        get => (string)GetValue(HighlightPatternProperty);
        set => SetValue(HighlightPatternProperty, value);
    }

    public bool UseRegex
    {
        get => (bool)GetValue(UseRegexProperty);
        set => SetValue(UseRegexProperty, value);
    }

    public bool CaseSensitive
    {
        get => (bool)GetValue(CaseSensitiveProperty);
        set => SetValue(CaseSensitiveProperty, value);
    }

    private static void OnAnyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((HighlightTextBlock)d).RebuildInlines();
    }

    public HighlightTextBlock()
    {
        DataContextChanged += (_, _) => Dispatcher.BeginInvoke(RebuildInlines, System.Windows.Threading.DispatcherPriority.Loaded);
        Loaded += (_, _) => RebuildInlines();
    }

    private void RebuildInlines()
    {
        Inlines.Clear();

        var text = Text;
        if (string.IsNullOrEmpty(text)) return;

        var pattern = HighlightPattern;
        if (string.IsNullOrEmpty(pattern))
        {
            Inlines.Add(new Run(text));
            return;
        }

        try
        {
            if (UseRegex)
            {
                var options = CaseSensitive ? RegexOptions.None : RegexOptions.IgnoreCase;
                var regex = new Regex(pattern, options);
                var lastPos = 0;

                foreach (Match match in regex.Matches(text))
                {
                    if (match.Index > lastPos)
                        Inlines.Add(new Run(text[lastPos..match.Index]));

                    Inlines.Add(new Run(text[match.Index..(match.Index + match.Length)])
                    {
                        Background = HighlightBrush,
                        Foreground = HighlightTextBrush
                    });

                    lastPos = match.Index + match.Length;
                }

                if (lastPos < text.Length)
                    Inlines.Add(new Run(text[lastPos..]));
                else if (lastPos == 0)
                    Inlines.Add(new Run(text));
            }
            else
            {
                var comparison = CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
                var lastPos = 0;
                int pos;

                while ((pos = text.IndexOf(pattern, lastPos, comparison)) >= 0)
                {
                    if (pos > lastPos)
                        Inlines.Add(new Run(text[lastPos..pos]));

                    Inlines.Add(new Run(text[pos..(pos + pattern.Length)])
                    {
                        Background = HighlightBrush,
                        Foreground = HighlightTextBrush
                    });

                    lastPos = pos + pattern.Length;
                }

                if (lastPos < text.Length)
                    Inlines.Add(new Run(text[lastPos..]));
                else if (lastPos == 0)
                    Inlines.Add(new Run(text));
            }
        }
        catch
        {
            Inlines.Add(new Run(text));
        }
    }
}
