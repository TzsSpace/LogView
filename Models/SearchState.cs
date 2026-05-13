using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace LogViewer.Models;

public class SearchState : INotifyPropertyChanged
{
    private string _pattern = "";
    private bool _useRegex;
    private bool _caseSensitive;

    public string Pattern
    {
        get => _pattern;
        set { _pattern = value; OnPropertyChanged(); }
    }

    public bool UseRegex
    {
        get => _useRegex;
        set { _useRegex = value; OnPropertyChanged(); }
    }

    public bool CaseSensitive
    {
        get => _caseSensitive;
        set { _caseSensitive = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
