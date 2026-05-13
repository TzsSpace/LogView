using System.IO;
using System.IO.MemoryMappedFiles;
using System.Text;
using LogViewer.Models;

namespace LogViewer.Services;

public sealed class LargeFileReader : IDisposable
{
    private MemoryMappedFile? _mmf;
    private MemoryMappedViewAccessor? _accessor;
    private FileStream? _fileStream;
    private long _fileSize;
    private Encoding _encoding = Encoding.UTF8;
    private long _bomLength;

    // Line offset table: _lineOffsets[i] = byte offset of the start of line i
    private List<long> _lineOffsets = [];
    private bool _indexBuilt;

    public long FileSize => _fileSize;
    public int LineCount => _lineOffsets.Count;
    public bool IsOpen => _mmf != null;
    public bool IndexBuilt => _indexBuilt;
    public string FilePath { get; private set; } = "";

    public event EventHandler<IndexProgressEventArgs>? IndexProgressChanged;

    public class IndexProgressEventArgs : EventArgs
    {
        public long BytesScanned { get; init; }
        public long TotalBytes { get; init; }
        public double Progress => TotalBytes > 0 ? (double)BytesScanned / TotalBytes : 0;
    }

    public void Open(string filePath)
    {
        Close();

        FilePath = filePath;
        _fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        _fileSize = _fileStream.Length;
        _mmf = MemoryMappedFile.CreateFromFile(_fileStream, null, 0, MemoryMappedFileAccess.Read, HandleInheritability.None, false);
        _accessor = _mmf.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);

        DetectEncoding();
        _indexBuilt = false;
        _lineOffsets.Clear();
    }

    public void Close()
    {
        _accessor?.Dispose();
        _mmf?.Dispose();
        _fileStream?.Dispose();
        _accessor = null;
        _mmf = null;
        _fileStream = null;
        _lineOffsets.Clear();
        _indexBuilt = false;
        FilePath = "";
        _fileSize = 0;
    }

    private void DetectEncoding()
    {
        if (_fileSize < 2) return;

        Span<byte> bom = stackalloc byte[4];
        int readCount = Math.Min(4, (int)_fileSize);
        for (int i = 0; i < readCount; i++)
            bom[i] = _accessor!.ReadByte(i);

        if (readCount >= 3 && bom[0] == 0xEF && bom[1] == 0xBB && bom[2] == 0xBF)
        {
            _encoding = Encoding.UTF8;
            _bomLength = 3;
        }
        else if (readCount >= 2 && bom[0] == 0xFF && bom[1] == 0xFE)
        {
            _encoding = Encoding.Unicode; // UTF-16 LE
            _bomLength = 2;
        }
        else if (readCount >= 2 && bom[0] == 0xFE && bom[1] == 0xFF)
        {
            _encoding = Encoding.BigEndianUnicode; // UTF-16 BE
            _bomLength = 2;
        }
        else
        {
            _encoding = DetectUtf8NoBom() ? Encoding.UTF8 : Encoding.Default;
            _bomLength = 0;
        }
    }

    private bool DetectUtf8NoBom()
    {
        long checkBytes = Math.Min(_fileSize, 8192);
        int validUtf8 = 0;
        int totalAscii = 0;
        long pos = 0;

        while (pos < checkBytes)
        {
            byte b = _accessor!.ReadByte(pos);
            if (b < 0x80)
            {
                totalAscii++;
                pos++;
            }
            else if ((b & 0xE0) == 0xC0)
            {
                if (pos + 1 >= checkBytes) break;
                byte b2 = _accessor.ReadByte(pos + 1);
                if ((b2 & 0xC0) == 0x80) { validUtf8++; pos += 2; }
                else return false;
            }
            else if ((b & 0xF0) == 0xE0)
            {
                if (pos + 2 >= checkBytes) break;
                byte b2 = _accessor.ReadByte(pos + 1);
                byte b3 = _accessor.ReadByte(pos + 2);
                if ((b2 & 0xC0) == 0x80 && (b3 & 0xC0) == 0x80) { validUtf8++; pos += 3; }
                else return false;
            }
            else if ((b & 0xF8) == 0xF0)
            {
                if (pos + 3 >= checkBytes) break;
                byte b2 = _accessor.ReadByte(pos + 1);
                byte b3 = _accessor.ReadByte(pos + 2);
                byte b4 = _accessor.ReadByte(pos + 3);
                if ((b2 & 0xC0) == 0x80 && (b3 & 0xC0) == 0x80 && (b4 & 0xC0) == 0x80) { validUtf8++; pos += 4; }
                else return false;
            }
            else
            {
                return false;
            }
        }

        return validUtf8 > 0 || totalAscii > 0;
    }

    public async Task BuildIndexAsync(CancellationToken ct = default)
    {
        if (_indexBuilt) return;

        var offsets = new List<long>((int)Math.Min(_fileSize / 80, 10_000_000));
        offsets.Add(_bomLength); // First line starts after BOM

        const int chunkSize = 4 * 1024 * 1024; // 4MB chunks
        byte[] buffer = new byte[chunkSize];
        long position = _bomLength;

        while (position < _fileSize)
        {
            ct.ThrowIfCancellationRequested();

            int bytesToRead = (int)Math.Min(chunkSize, _fileSize - position);
            int bytesRead = _fileStream!.Read(buffer, 0, bytesToRead);

            for (int i = 0; i < bytesRead; i++)
            {
                byte b = buffer[i];
                if (b == '\n')
                {
                    long lineStart = position + i + 1;
                    if (lineStart < _fileSize)
                        offsets.Add(lineStart);
                }
                else if (b == '\r')
                {
                    long nextPos = position + i + 1;
                    if (nextPos < _fileSize)
                    {
                        byte nextByte = _accessor!.ReadByte(nextPos);
                        if (nextByte == '\n')
                            continue; // \r\n pair — \n will add the offset
                    }
                    // Standalone \r
                    long lineStart = position + i + 1;
                    if (lineStart < _fileSize)
                        offsets.Add(lineStart);
                }
            }

            position += bytesRead;

            IndexProgressChanged?.Invoke(this, new IndexProgressEventArgs
            {
                BytesScanned = position,
                TotalBytes = _fileSize
            });
        }

        // Remove last offset if it points to EOF (trailing newline case)
        while (offsets.Count > 1 && offsets[^1] >= _fileSize)
            offsets.RemoveAt(offsets.Count - 1);

        _lineOffsets = offsets;
        _indexBuilt = true;
    }

    public string GetLine(int lineNumber)
    {
        if (lineNumber < 0 || lineNumber >= _lineOffsets.Count)
            throw new ArgumentOutOfRangeException(nameof(lineNumber));

        long start = _lineOffsets[lineNumber];
        long end = lineNumber + 1 < _lineOffsets.Count ? _lineOffsets[lineNumber + 1] : _fileSize;
        long lineLength = end - start;

        // Remove trailing \r\n or \n
        if (lineLength > 0)
        {
            byte lastByte = _accessor!.ReadByte(start + lineLength - 1);
            if (lastByte == '\n' && lineLength > 1)
            {
                lineLength--;
                byte secondLast = _accessor.ReadByte(start + lineLength - 1);
                if (secondLast == '\r') lineLength--;
            }
            else if (lastByte == '\r')
            {
                lineLength--;
            }
        }

        if (lineLength <= 0) return "";
        if (lineLength > 100_000) lineLength = 100_000; // Truncate extremely long lines

        byte[] bytes = new byte[lineLength];
        _accessor!.ReadArray(start, bytes, 0, (int)lineLength);

        return _encoding.GetString(bytes);
    }

    public List<string> GetLines(int startLine, int count)
    {
        var lines = new List<string>(count);
        int end = Math.Min(startLine + count, _lineOffsets.Count);
        for (int i = startLine; i < end; i++)
            lines.Add(GetLine(i));
        return lines;
    }

    public async Task<List<SearchResult>> SearchAsync(string pattern, bool useRegex, bool caseSensitive,
        CancellationToken ct = default)
    {
        var results = new List<SearchResult>();
        if (string.IsNullOrEmpty(pattern)) return results;

        var regex = useRegex
            ? new System.Text.RegularExpressions.Regex(pattern,
                caseSensitive ? System.Text.RegularExpressions.RegexOptions.None : System.Text.RegularExpressions.RegexOptions.IgnoreCase)
            : null;

        var comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

        const int batchSize = 5000;
        int totalLines = _lineOffsets.Count;

        for (int batchStart = 0; batchStart < totalLines; batchStart += batchSize)
        {
            ct.ThrowIfCancellationRequested();

            int batchEnd = Math.Min(batchStart + batchSize, totalLines);
            var lines = GetLines(batchStart, batchEnd - batchStart);

            for (int i = 0; i < lines.Count; i++)
            {
                int lineNum = batchStart + i;
                string line = lines[i];

                bool match;
                if (regex != null)
                    match = regex.IsMatch(line);
                else
                    match = line.Contains(pattern, comparison);

                if (match)
                {
                    results.Add(new SearchResult
                    {
                        LineNumber = lineNum,
                        Offset = _lineOffsets[lineNum],
                        Text = line.Length > 200 ? line[..200] + "..." : line,
                        FullText = line
                    });
                }
            }

            await Task.Yield();
        }

        return results;
    }

    public void Dispose()
    {
        Close();
    }
}
