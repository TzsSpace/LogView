using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace LogViewer.Controls;

public class HighlightTextBlock : TextBlock
{
    public static readonly DependencyProperty ContentTextProperty =
        DependencyProperty.Register(nameof(ContentText), typeof(string), typeof(HighlightTextBlock),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnAnyChanged));

    public static readonly DependencyProperty HighlightPatternProperty =
        DependencyProperty.Register(nameof(HighlightPattern), typeof(string), typeof(HighlightTextBlock),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnAnyChanged));

    public static readonly DependencyProperty UseRegexProperty =
        DependencyProperty.Register(nameof(UseRegex), typeof(bool), typeof(HighlightTextBlock),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, OnAnyChanged));

    public static readonly DependencyProperty CaseSensitiveProperty =
        DependencyProperty.Register(nameof(CaseSensitive), typeof(bool), typeof(HighlightTextBlock),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, OnAnyChanged));

    private static readonly Brush HighlightBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xF1, 0x76));
    private static readonly Brush HighlightTextBrush = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33));
    private static readonly Brush DefaultForeground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33));

    public string ContentText
    {
        get => (string)GetValue(ContentTextProperty);
        set => SetValue(ContentTextProperty, value);
    }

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

    static HighlightTextBlock()
    {
        ForegroundProperty.OverrideMetadata(typeof(HighlightTextBlock),
            new FrameworkPropertyMetadata(DefaultForeground, OnForegroundChanged));
    }

    private static void OnForegroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((HighlightTextBlock)d).RebuildInlines();
    }

    private static void OnAnyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((HighlightTextBlock)d).RebuildInlines();
    }

    public HighlightTextBlock() { }

    private Brush NormalBrush
    {
        get
        {
            var fg = Foreground as SolidColorBrush;
            return (fg != null && fg.Color.A > 0 && fg.Color != Colors.Transparent) ? fg : DefaultForeground;
        }
    }

    private void RebuildInlines()
    {
        Inlines.Clear();

        var text = ContentText;
        if (string.IsNullOrEmpty(text)) return;

        var pattern = HighlightPattern;
        if (string.IsNullOrEmpty(pattern))
        {
            Inlines.Add(new Run(text) { Foreground = NormalBrush });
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
                        Inlines.Add(new Run(text[lastPos..match.Index]) { Foreground = NormalBrush });

                    Inlines.Add(new Run(text[match.Index..(match.Index + match.Length)])
                    {
                        Background = HighlightBrush,
                        Foreground = HighlightTextBrush
                    });

                    lastPos = match.Index + match.Length;
                }

                if (lastPos < text.Length)
                    Inlines.Add(new Run(text[lastPos..]) { Foreground = NormalBrush });
                else if (lastPos == 0)
                    Inlines.Add(new Run(text) { Foreground = NormalBrush });
            }
            else
            {
                var comparison = CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
                var lastPos = 0;
                int pos;

                while ((pos = text.IndexOf(pattern, lastPos, comparison)) >= 0)
                {
                    if (pos > lastPos)
                        Inlines.Add(new Run(text[lastPos..pos]) { Foreground = NormalBrush });

                    Inlines.Add(new Run(text[pos..(pos + pattern.Length)])
                    {
                        Background = HighlightBrush,
                        Foreground = HighlightTextBrush
                    });

                    lastPos = pos + pattern.Length;
                }

                if (lastPos < text.Length)
                    Inlines.Add(new Run(text[lastPos..]) { Foreground = NormalBrush });
                else if (lastPos == 0)
                    Inlines.Add(new Run(text) { Foreground = NormalBrush });
            }
        }
        catch
        {
            Inlines.Add(new Run(text) { Foreground = NormalBrush });
        }
    }
}
