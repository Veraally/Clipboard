using System.Collections.Concurrent;

namespace ClipboardHistory.Services;

/// <summary>缩略图内存缓存 — 基于 FIFO 淘汰策略，削减重复磁盘 IO</summary>
public class ThumbnailCache
{
    private readonly ConcurrentDictionary<string, byte[]> _cache = new();
    private readonly Queue<string> _order = new();
    private readonly object _lock = new();
    private readonly int _maxSize;

    public ThumbnailCache(int maxSize = 50) => _maxSize = maxSize;

    public bool TryGetValue(string key, out byte[]? value) =>
        _cache.TryGetValue(key, out value);

    public void Set(string key, byte[] data)
    {
        lock (_lock)
        {
            if (_cache.ContainsKey(key))
            {
                _cache[key] = data; // 更新已有条目，不改变 FIFO 顺序
                return;
            }
            while (_order.Count >= _maxSize)
            {
                var oldest = _order.Dequeue();
                _cache.TryRemove(oldest, out _);
            }
            _order.Enqueue(key);
        }
        _cache[key] = data;
    }

    public void Remove(string key)
    {
        _cache.TryRemove(key, out _);
        // FIFO 队列里残留无妨，下次 Set 逐出时 TryRemove 已不存在
    }

    public void Clear()
    {
        _cache.Clear();
        lock (_lock) { _order.Clear(); }
    }

    public int Count => _cache.Count;
}
