using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using LogViewer.Controls;
using LogViewer.Models;
using LogViewer.Services;

namespace LogViewer;

public partial class MainWindow : Window
{
    private LargeFileReader _reader = new();
    private List<SearchResult> _searchResults = [];
    private int _currentSearchIndex = -1;
    private CancellationTokenSource? _searchCts;
    private CancellationTokenSource? _indexCts;
    private string _currentLang = "zh";
    private SearchState _searchState = null!;

    public MainWindow()
    {
        InitializeComponent();
        LoadWindowIcon();
        _searchState = (SearchState)FindResource("SearchState");
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Copy, OnCopy));
    }

    private void LoadWindowIcon()
    {
        var iconPath = System.IO.Path.Combine(AppContext.BaseDirectory, "app.ico");
        if (System.IO.File.Exists(iconPath))
        {
            Icon = new System.Windows.Media.Imaging.BitmapImage(new Uri(iconPath));
        }
    }

    private void OnCopy(object sender, ExecutedRoutedEventArgs e)
    {
        CopySelectedLine();
    }

    private void CopyLine_Click(object sender, RoutedEventArgs e)
    {
        CopySelectedLine();
    }

    private void CopySelectedLine()
    {
        if (LogListView.SelectedItem is LogLine line)
            Clipboard.SetText(line.Text);
    }

    private void CloseDetail_Click(object sender, MouseButtonEventArgs e)
    {
        ShowDetailBar(false);
    }

    private void DetailSelectAll_Click(object sender, RoutedEventArgs e)
    {
        DetailText.SelectAll();
    }

    private void ShowDetailBar(bool show)
    {
        if (show)
        {
            DetailBar.Visibility = Visibility.Visible;
            DetailSplitter.Visibility = Visibility.Visible;
            DetailRow.Height = new GridLength(100);
            DetailRow.MinHeight = 40;
            DetailRow.MaxHeight = 400;
        }
        else
        {
            DetailBar.Visibility = Visibility.Collapsed;
            DetailSplitter.Visibility = Visibility.Collapsed;
            DetailRow.Height = new GridLength(0);
            DetailRow.MinHeight = 0;
            DetailRow.MaxHeight = 0;
        }
    }

    #region Language

    private void SwitchLang_EN(object sender, RoutedEventArgs e) => SwitchLanguage("en");
    private void SwitchLang_ZH(object sender, RoutedEventArgs e) => SwitchLanguage("zh");

    private void SwitchLanguage(string lang)
    {
        if (lang == _currentLang) return;
        _currentLang = lang;

        App.LoadLanguage(lang);

        if (WrapCheck.IsChecked != WrapMenuCheck.IsChecked)
        {
            WrapCheck.IsChecked = WrapMenuCheck.IsChecked;
            ApplyWrapMode(WrapCheck.IsChecked == true);
        }
    }

    private string L(string key) => Application.Current.TryFindResource(key) as string ?? key;

    #endregion

    #region Menu

    private void Exit_Click(object sender, RoutedEventArgs e) => Close();

    private void WrapMenu_Changed(object sender, RoutedEventArgs e)
    {
        WrapCheck.IsChecked = WrapMenuCheck.IsChecked;
        ApplyWrapMode(WrapCheck.IsChecked == true);
    }

    #endregion

    #region File Open / Drop

    private void OpenFile_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Filter = L("FileFilter")
        };
        if (dlg.ShowDialog() == true)
            OpenFile(dlg.FileName);
    }

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files.Length > 0)
                OpenFile(files[0]);
        }
    }

    private async void OpenFile(string filePath)
    {
        try
        {
            _indexCts?.Cancel();
            _searchCts?.Cancel();
            _reader.Close();
            _searchResults.Clear();
            _currentSearchIndex = -1;
            SearchStatus.Text = "";
            SearchResultList.ItemsSource = null;
            HideSearchPanel();

            _reader.Open(filePath);
            StatusText.Text = $"{L("Status_Indexing")} {System.IO.Path.GetFileName(filePath)}...";
            FileSizeText.Text = FormatSize(_reader.FileSize);
            Mouse.OverrideCursor = Cursors.Wait;

            _indexCts = new CancellationTokenSource();
            _reader.IndexProgressChanged += Reader_IndexProgressChanged;

            await _reader.BuildIndexAsync(_indexCts.Token);

            _reader.IndexProgressChanged -= Reader_IndexProgressChanged;

            LogListView.ItemsSource = new VirtualLogLineList(_reader);

            StatusText.Text = $"{System.IO.Path.GetFileName(filePath)} — {_reader.LineCount:N0} {L("Status_Lines")}";
            Title = $"LogViewer — {System.IO.Path.GetFileName(filePath)}";
        }
        catch (OperationCanceledException)
        {
            StatusText.Text = L("Status_IndexCancelled");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"{L("Msg_OpenFile")}: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            StatusText.Text = L("Status_ErrorOpen");
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }
    }

    private void Reader_IndexProgressChanged(object? sender, LargeFileReader.IndexProgressEventArgs e)
    {
        Dispatcher.InvokeAsync(() =>
        {
            StatusText.Text = $"{L("Status_Indexing")}... {e.Progress:P0} ({FormatSize(e.BytesScanned)} / {FormatSize(e.TotalBytes)})";
        }, System.Windows.Threading.DispatcherPriority.Background);
    }

    #endregion

    #region Search

    private async void Search_Click(object sender, RoutedEventArgs e)
    {
        await DoSearch();
    }

    private async void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            await DoSearch();
    }

    private async Task DoSearch()
    {
        var pattern = SearchBox.Text;
        if (string.IsNullOrEmpty(pattern)) return;
        if (!_reader.IsOpen) return;

        _searchState.Pattern = pattern;
        _searchState.UseRegex = RegexCheck.IsChecked == true;
        _searchState.CaseSensitive = CaseCheck.IsChecked == true;

        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();

        SearchStatus.Text = L("Search_Searching");
        Mouse.OverrideCursor = Cursors.Wait;

        try
        {
            _searchResults = await _reader.SearchAsync(
                pattern, RegexCheck.IsChecked == true, CaseCheck.IsChecked == true, _searchCts.Token);
            _currentSearchIndex = _searchResults.Count > 0 ? 0 : -1;

            if (_searchResults.Count > 0)
            {
                SearchStatus.Text = $"{_searchResults.Count:N0} {L("Search_Match")}";
                ShowSearchPanel();
                SearchResultList.ItemsSource = _searchResults;
                NavigateToSearchResult();
            }
            else
            {
                SearchStatus.Text = L("Search_NoMatch");
                HideSearchPanel();
            }
        }
        catch (OperationCanceledException)
        {
            SearchStatus.Text = L("Search_Cancelled");
        }
        catch (Exception ex)
        {
            SearchStatus.Text = $"{L("Search_Error")}: {ex.Message}";
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }
    }

    private async void Extract_Click(object sender, RoutedEventArgs e)
    {
        var pattern = SearchBox.Text;
        if (string.IsNullOrEmpty(pattern)) return;
        if (!_reader.IsOpen) return;

        _searchState.Pattern = pattern;
        _searchState.UseRegex = RegexCheck.IsChecked == true;
        _searchState.CaseSensitive = CaseCheck.IsChecked == true;

        Mouse.OverrideCursor = Cursors.Wait;
        SearchStatus.Text = L("Search_Searching");

        try
        {
            var results = await _reader.SearchAsync(
                pattern, RegexCheck.IsChecked == true, CaseCheck.IsChecked == true);

            if (results.Count == 0)
            {
                SearchStatus.Text = L("Search_NoMatch");
                return;
            }

            _searchResults = results;
            _currentSearchIndex = 0;
            SearchStatus.Text = $"{results.Count:N0} {L("Search_Match")}";

            var win = new ExtractWindow { Owner = this };
            win.SetResults(results, pattern, RegexCheck.IsChecked == true, CaseCheck.IsChecked == true);
            win.JumpToLineRequested += lineIndex =>
            {
                Dispatcher.Invoke(() =>
                {
                    LogListView.SelectedIndex = lineIndex;
                    ScrollToLine(lineIndex);
                });
            };
            win.Show();
        }
        catch (Exception ex)
        {
            SearchStatus.Text = $"{L("Search_Error")}: {ex.Message}";
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }
    }

    private void SearchNext_Click(object sender, RoutedEventArgs e)
    {
        if (_searchResults.Count == 0) return;
        _currentSearchIndex = (_currentSearchIndex + 1) % _searchResults.Count;
        NavigateToSearchResult();
    }

    private void SearchPrev_Click(object sender, RoutedEventArgs e)
    {
        if (_searchResults.Count == 0) return;
        _currentSearchIndex = (_currentSearchIndex - 1 + _searchResults.Count) % _searchResults.Count;
        NavigateToSearchResult();
    }

    private void NavigateToSearchResult()
    {
        if (_currentSearchIndex < 0 || _currentSearchIndex >= _searchResults.Count) return;
        var result = _searchResults[_currentSearchIndex];
        int lineIndex = (int)result.LineNumber;

        LogListView.SelectedIndex = lineIndex;
        ScrollToLine(lineIndex);

        if (_currentSearchIndex < SearchResultList.Items.Count)
        {
            SearchResultList.SelectedIndex = _currentSearchIndex;
            SearchResultList.ScrollIntoView(SearchResultList.Items[_currentSearchIndex]!);
        }

        SearchStatus.Text = $"{_currentSearchIndex + 1} / {_searchResults.Count} {L("Search_Match")}";
    }

    private void SearchResultList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SearchResultList.SelectedIndex >= 0 && SearchResultList.SelectedIndex < _searchResults.Count)
        {
            _currentSearchIndex = SearchResultList.SelectedIndex;
            var result = _searchResults[_currentSearchIndex];
            int lineIndex = (int)result.LineNumber;
            LogListView.SelectedIndex = lineIndex;
            ScrollToLine(lineIndex);
            SearchStatus.Text = $"{_currentSearchIndex + 1} / {_searchResults.Count} {L("Search_Match")}";
        }
    }

    private void CloseSearchPanel_Click(object sender, RoutedEventArgs e)
    {
        HideSearchPanel();
    }

    private void ShowSearchPanel()
    {
        SearchPanelRow.Height = new GridLength(200);
        SearchPanelRow.MinHeight = 80;
        SearchPanelRow.MaxHeight = 2000;
        SearchSplitter.Visibility = Visibility.Visible;
    }

    private void HideSearchPanel()
    {
        SearchPanelRow.Height = new GridLength(0);
        SearchPanelRow.MinHeight = 0;
        SearchPanelRow.MaxHeight = 0;
        SearchSplitter.Visibility = Visibility.Collapsed;
    }

    #endregion

    #region Scroll

    private void ScrollToLine(int lineIndex)
    {
        if (lineIndex < 0 || lineIndex >= LogListView.Items.Count) return;

        var scrollViewer = FindVisualChild<ScrollViewer>(LogListView);
        if (scrollViewer != null)
        {
            double extentHeight = scrollViewer.ExtentHeight;
            double viewportHeight = scrollViewer.ViewportHeight;
            int totalCount = LogListView.Items.Count;

            if (totalCount > 0 && extentHeight > 0)
            {
                double estimatedItemHeight = extentHeight / totalCount;
                double targetOffset = lineIndex * estimatedItemHeight - viewportHeight / 3;
                targetOffset = Math.Max(0, Math.Min(targetOffset, extentHeight - viewportHeight));
                scrollViewer.ScrollToVerticalOffset(targetOffset);
            }
        }

        LogListView.UpdateLayout();
        LogListView.ScrollIntoView(LogListView.Items[lineIndex]!);
    }

    private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T result)
                return result;
            var descendant = FindVisualChild<T>(child);
            if (descendant != null)
                return descendant;
        }
        return null;
    }

    #endregion

    #region Wrap Mode

    private void WrapCheck_Changed(object sender, RoutedEventArgs e)
    {
        bool isWrap = WrapCheck.IsChecked == true;
        WrapMenuCheck.IsChecked = isWrap;
        ApplyWrapMode(isWrap);
    }

    private void ApplyWrapMode(bool isWrap)
    {
        ScrollViewer.SetHorizontalScrollBarVisibility(LogListView,
            isWrap ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto);

        if (LogListView.View is GridView gridView && gridView.Columns.Count >= 2)
        {
            gridView.Columns[1].CellTemplate = CreateContentTemplate(isWrap);
        }
    }

    private DataTemplate CreateContentTemplate(bool wrap)
    {
        var template = new DataTemplate();

        var hlb = new FrameworkElementFactory(typeof(HighlightTextBlock));
        hlb.SetValue(HighlightTextBlock.ContentTextProperty, new Binding("Text") { Mode = BindingMode.OneWay });
        hlb.SetValue(HighlightTextBlock.ForegroundProperty, new Binding("ForegroundBrush"));
        hlb.SetValue(HighlightTextBlock.HighlightPatternProperty, new Binding("Pattern") { Source = _searchState });
        hlb.SetValue(HighlightTextBlock.UseRegexProperty, new Binding("UseRegex") { Source = _searchState });
        hlb.SetValue(HighlightTextBlock.CaseSensitiveProperty, new Binding("CaseSensitive") { Source = _searchState });
        hlb.SetValue(TextOptions.TextFormattingModeProperty, TextFormattingMode.Display);

        if (wrap)
        {
            hlb.SetValue(HighlightTextBlock.TextWrappingProperty, TextWrapping.Wrap);
            hlb.SetValue(HighlightTextBlock.MaxHeightProperty, 200.0);
        }

        template.VisualTree = hlb;
        return template;
    }

    #endregion

    #region Go To Line

    private void GotoBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            GotoLine();
    }

    private void Goto_Click(object sender, RoutedEventArgs e)
    {
        GotoLine();
    }

    private void GotoLine()
    {
        if (!_reader.IsOpen) return;
        if (int.TryParse(GotoBox.Text, out int lineNum) && lineNum >= 1 && lineNum <= _reader.LineCount)
        {
            int index = lineNum - 1;
            LogListView.SelectedIndex = index;
            ScrollToLine(index);
        }
    }

    #endregion

    #region Selection & Status

    private void LogListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LogListView.SelectedIndex >= 0)
        {
            StatusText.Text = $"{L("Status_Line")} {LogListView.SelectedIndex + 1} / {_reader.LineCount:N0}";
            if (LogListView.SelectedItem is LogLine line)
            {
                DetailText.Text = line.Text;
                ShowDetailBar(true);
            }
        }
        else
        {
            ShowDetailBar(false);
        }
    }

    private void LogListView_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Shift)
        {
            int jump = e.Delta > 0 ? -100 : 100;
            int target = Math.Clamp(LogListView.SelectedIndex + jump, 0, LogListView.Items.Count - 1);
            LogListView.SelectedIndex = target;
            ScrollToLine(target);
            e.Handled = true;
        }
    }

    #endregion

    #region Utility

    private static string FormatSize(long bytes)
    {
        return bytes switch
        {
            < 1024 => $"{bytes} B",
            < 1024 * 1024 => $"{bytes / 1024.0:F1} KB",
            < 1024 * 1024 * 1024 => $"{bytes / (1024.0 * 1024):F1} MB",
            _ => $"{bytes / (1024.0 * 1024 * 1024):F2} GB"
        };
    }

    protected override void OnClosed(EventArgs e)
    {
        _searchCts?.Cancel();
        _indexCts?.Cancel();
        _reader.Dispose();
        base.OnClosed(e);
    }

    #endregion
}
