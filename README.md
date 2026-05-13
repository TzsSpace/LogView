# LogViewer

A lightweight, portable Windows log file viewer built with WPF (.NET 8). Designed for developers who need to quickly open, search, and navigate large log files without waiting for them to load into memory.

## Features

- **Large file support** — Memory-mapped file reading, no need to load the entire file into memory
- **Fast search** — Keyword and regex search with match highlighting
- **Search extract** — Batch display of all matches with secondary filtering and pagination
- **Virtual scrolling** — LRU-cached virtualized list for smooth scrolling through millions of lines
- **Word wrap** — Toggle wrap mode for long lines
- **Go to line** — Jump to any line number instantly
- **Drag & drop** — Drop a file onto the window to open it
- **Multi-language** — Chinese / English UI switching at runtime
- **Log level colors** — ERROR, WARN, INFO, DEBUG lines are color-coded
- **Portable** — Self-contained publish, no .NET runtime installation required

## Screenshots

> Drag and drop or click **Open** to load a log file. Use the toolbar to search, extract matches, toggle options, or jump to a line.

## Download & Run

### Option 1: Pre-built Release

Download the latest release from the [Releases](https://github.com/TzsSpace/LogView/releases) page, extract the ZIP, and run `LogViewer.exe`.

### Option 2: Build from Source

**Prerequisites:** .NET 8 SDK

```bash
git clone https://github.com/TzsSpace/LogView.git
cd LogView
```

**Debug run:**

```bash
dotnet run
```

**Publish self-contained (no .NET runtime needed on target machine):**

```bash
dotnet publish -c Release -r win-x64 --self-contained -o ./publish
```

Then copy the `publish/` folder to any Windows machine and run `LogViewer.exe`.

## Usage

| Action | How |
|---|---|
| Open a file | Menu → File → Open, or drag & drop a file onto the window |
| Search | Type in the search box and press Enter or click **Search** |
| Navigate results | Click **▲** / **▼** to jump between matches |
| Extract matches | Click **Extract** to open a batch view of all matches |
| Regex search | Check the **Regex** checkbox |
| Case sensitive | Check the **Case** checkbox |
| Word wrap | Check the **Wrap** checkbox or Menu → View → Word Wrap |
| Go to line | Enter a line number in the **Go to** box and press Enter |
| Copy text | Select a line, then Ctrl+C |
| Fast scroll | Hold Shift + mouse wheel to jump 100 lines at a time |
| Switch language | Menu → Language → English / 中文 |

## Tech Stack

- **Framework:** WPF on .NET 8
- **File I/O:** `MemoryMappedFile` + line index for efficient large file access
- **Virtualization:** Custom `IList` implementation with LRU cache (500 items)
- **Localization:** Runtime `XamlReader.Load` for language resource dictionaries
- **Highlighting:** Custom `HighlightTextBlock` control with inline text highlighting

## Project Structure

```
LogViewer/
├── App.xaml / App.xaml.cs          # Application entry, language loading
├── MainWindow.xaml / .cs           # Main window UI and logic
├── ExtractWindow.xaml / .cs        # Search extract popup
├── Controls/
│   └── HighlightTextBlock.cs       # Custom text block with search highlighting
├── Models/
│   ├── LogLine.cs                  # Log line model with level detection
│   ├── SearchResult.cs             # Search result model
│   └── SearchState.cs              # Shared search state for binding
├── Services/
│   ├── LargeFileReader.cs          # Memory-mapped file reader with index
│   └── VirtualLogLineList.cs       # Virtualized list with LRU cache
├── Languages/
│   ├── en.xaml                     # English resource dictionary
│   └── zh.xaml                     # Chinese resource dictionary
├── app.ico                         # Application icon
└── LogViewer.csproj
```

## License

MIT
