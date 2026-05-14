using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LogViewer.Controls;
using LogViewer.Models;

namespace LogViewer;

public partial class ExtractWindow : Window
{
    private List<LogLine> _allResults = [];
    private List<LogLine> _filteredResults = [];
    private int _currentPage;
    private SearchState _extractSearchState = null!;

    public event Action<int>? JumpToLineRequested;

    public ExtractWindow()
    {
        InitializeComponent();
        _extractSearchState = (SearchState)FindResource("ExtractSearchState");
    }

    public void SetResults(List<SearchResult> results, string pattern, bool useRegex, bool caseSensitive)
    {
        _allResults = results.Select(r => new LogLine { LineNumber = (int)r.LineNumber + 1, Text = r.FullText ?? r.Text }).ToList();
        _filteredResults = new List<LogLine>(_allResults);

        // Set initial highlight state from main search
        _extractSearchState.Pattern = pattern;
        _extractSearchState.UseRegex = useRegex;
        _extractSearchState.CaseSensitive = caseSensitive;

        _currentPage = 0;
        ShowBatch();
    }

    private int BatchSize => int.Parse(((ComboBoxItem)BatchSizeCombo.SelectedItem!).Content.ToString()!);

    private void ShowBatch()
    {
        int batchSize = BatchSize;
        int totalPages = (_filteredResults.Count + batchSize - 1) / batchSize;

        if (_currentPage >= totalPages) _currentPage = totalPages - 1;
        if (_currentPage < 0) _currentPage = 0;

        int skip = _currentPage * batchSize;
        var batch = _filteredResults.Skip(skip).Take(batchSize).ToList();

        ResultListView.ItemsSource = batch;

        PageInfoText.Text = _filteredResults.Count > 0
            ? $"第 {_currentPage + 1} 批 / 共 {totalPages} 批"
            : "无结果";

        MatchCountText.Text = $"共 {_filteredResults.Count:N0} 条";
        PrevBatchBtn.IsEnabled = _currentPage > 0;
        NextBatchBtn.IsEnabled = _currentPage < totalPages - 1;

        StatusText.Text = $"显示 {skip + 1}-{Math.Min(skip + batchSize, _filteredResults.Count)} / 共 {_filteredResults.Count}";
    }

    private void PrevBatch_Click(object sender, RoutedEventArgs e)
    {
        _currentPage--;
        ShowBatch();
    }

    private void NextBatch_Click(object sender, RoutedEventArgs e)
    {
        _currentPage++;
        ShowBatch();
    }

    private void FilterBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) ApplyFilter();
    }

    private void Filter_Click(object sender, RoutedEventArgs e)
    {
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var pattern = FilterBox.Text;

        if (string.IsNullOrEmpty(pattern))
        {
            _filteredResults = new List<LogLine>(_allResults);
        }
        else
        {
            var useRegex = FilterRegexCheck.IsChecked == true;
            var caseSensitive = FilterCaseCheck.IsChecked == true;
            var comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

            System.Text.RegularExpressions.Regex? regex = null;
            if (useRegex)
            {
                try
                {
                    var options = caseSensitive
                        ? System.Text.RegularExpressions.RegexOptions.None
                        : System.Text.RegularExpressions.RegexOptions.IgnoreCase;
                    regex = new System.Text.RegularExpressions.Regex(pattern, options);
                }
                catch
                {
                    MessageBox.Show("正则表达式无效", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            _filteredResults = _allResults.Where(line =>
            {
                if (regex != null) return regex.IsMatch(line.Text);
                return line.Text.Contains(pattern, comparison);
            }).ToList();
        }

        // Update highlight for filtered results
        _extractSearchState.Pattern = pattern;
        _extractSearchState.UseRegex = FilterRegexCheck.IsChecked == true;
        _extractSearchState.CaseSensitive = FilterCaseCheck.IsChecked == true;

        _currentPage = 0;
        ShowBatch();
    }

    private void ResultListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ResultListView.SelectedItem is LogLine line)
        {
            DetailText.Text = line.Text;
            DetailBar.Visibility = Visibility.Visible;
        }
        else
        {
            DetailBar.Visibility = Visibility.Collapsed;
        }
    }

    private void CopyLine_Click(object sender, RoutedEventArgs e)
    {
        if (ResultListView.SelectedItem is LogLine line)
            Clipboard.SetText(line.Text);
    }

    private void ResultListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ResultListView.SelectedItem is LogLine line)
        {
            JumpToLineRequested?.Invoke(line.LineNumber - 1);
        }
    }
}
