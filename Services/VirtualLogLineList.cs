using System.Collections;
using LogViewer.Models;
using LogViewer.Services;

namespace LogViewer;

/// <summary>
/// Lazy IList that creates LogLine objects on demand from LargeFileReader.
/// Uses an LRU cache to avoid re-reading lines during scroll.
/// </summary>
public class VirtualLogLineList : IList
{
    private readonly LargeFileReader _reader;
    private readonly int _cacheSize;
    private readonly Dictionary<int, LinkedListNode<CacheEntry>> _cacheMap;
    private readonly LinkedList<CacheEntry> _cacheList;

    private class CacheEntry
    {
        public int LineIndex { get; init; }
        public LogLine Line { get; init; } = null!;
    }

    public VirtualLogLineList(LargeFileReader reader, int cacheSize = 500)
    {
        _reader = reader;
        _cacheSize = cacheSize;
        _cacheMap = new Dictionary<int, LinkedListNode<CacheEntry>>(cacheSize);
        _cacheList = new LinkedList<CacheEntry>();
    }

    public object? this[int index]
    {
        get
        {
            if (index < 0 || index >= _reader.LineCount)
                return null;

            if (_cacheMap.TryGetValue(index, out var node))
            {
                _cacheList.Remove(node);
                _cacheList.AddFirst(node);
                return node.Value.Line;
            }

            var line = new LogLine { LineNumber = index + 1, Text = _reader.GetLine(index) };

            var entry = new CacheEntry { LineIndex = index, Line = line };
            var newNode = _cacheList.AddFirst(entry);
            _cacheMap[index] = newNode;

            while (_cacheMap.Count > _cacheSize)
            {
                var last = _cacheList.Last!;
                _cacheMap.Remove(last.Value.LineIndex);
                _cacheList.RemoveLast();
            }

            return line;
        }
        set => throw new NotSupportedException();
    }

    public int Count => _reader.LineCount;
    public bool IsFixedSize => true;
    public bool IsReadOnly => true;
    public bool IsSynchronized => false;
    public object SyncRoot => this;

    public bool Contains(object? value) => value is LogLine ll && ll.LineNumber >= 1 && ll.LineNumber <= _reader.LineCount;

    public int IndexOf(object? value)
    {
        if (value is LogLine ll)
            return ll.LineNumber - 1; // Convert 1-based LineNumber to 0-based index
        return -1;
    }

    public void CopyTo(Array array, int index) => throw new NotSupportedException();
    public IEnumerator GetEnumerator()
    {
        for (int i = 0; i < Count; i++)
            yield return this[i];
    }

    public int Add(object? value) => throw new NotSupportedException();
    public void Clear() => throw new NotSupportedException();
    public void Insert(int index, object? value) => throw new NotSupportedException();
    public void Remove(object? value) => throw new NotSupportedException();
    public void RemoveAt(int index) => throw new NotSupportedException();
}
