using System.Security.Cryptography;
using System.Text;
using ClipboardHistory.Models;

namespace ClipboardHistory.Services;

public class ClipboardService : IDisposable
{
    private readonly DatabaseService _db;
    private readonly System.Timers.Timer _timer;
    private readonly ThumbnailCache _thumbCache;
    private string _lastHash = "";
    private DateTime _lastHashTime = DateTime.MinValue;
    private readonly HashSet<string> _recentTexts = new(); // 追加去重
    private readonly HashSet<string> _recentlyDeleted = new(); // 删除后防重复添加
    private readonly object _stateLock = new(); // 读写锁 — 管控并发写入共享集合
    public event Action<ClipItem>? OnNewClip;

    public ClipboardService(DatabaseService db, ThumbnailCache? thumbCache = null)
    {
        _db = db;
        _thumbCache = thumbCache ?? new ThumbnailCache();
        _timer = new System.Timers.Timer(300);
        _timer.Elapsed += (_, _) => CheckClipboard();
        _timer.AutoReset = true;
    }

    /// <summary>暴露缓存引用，供外部注册 WebResourceRequested 拦截</summary>
    public ThumbnailCache Cache => _thumbCache;

    public void Start() => _timer.Start();
    public void Stop() => _timer.Stop();

    private void CheckClipboard()
    {
        try
        {
            // 必须在 STA 线程上访问剪贴板
            if (System.Windows.Forms.Application.OpenForms.Count > 0)
            {
                var form = System.Windows.Forms.Application.OpenForms[0];
                form?.BeginInvoke(() =>
                {
                    try { PollClipboard(); }
                    catch { /* 剪贴板偶尔繁忙 */ }
                });
            }
        }
        catch { }
    }

    private void PollClipboard()
    {
        if (System.Windows.Forms.Clipboard.ContainsText())
        {
            var text = System.Windows.Forms.Clipboard.GetText();
            if (string.IsNullOrWhiteSpace(text) || text.Length > 100000) return;

            var hash = ComputeHash(text);
            if (IsDuplicate(hash)) return;
            lock (_stateLock)
            {
                if (_recentTexts.Contains(text[..Math.Min(100, text.Length)]))
                    return;
                _lastHash = hash;
                _lastHashTime = DateTime.Now;
                _recentTexts.Add(text[..Math.Min(100, text.Length)]);
            }

            var clip = new ClipItem
            {
                Type = ClipType.Text,
                Content = text,
                ContentHash = hash,
                CharCount = text.Length
            };
            _db.AddClip(clip);
            CleanupIfNeeded();
            OnNewClip?.Invoke(clip);
        }
        else if (System.Windows.Forms.Clipboard.ContainsImage())
        {
            var img = System.Windows.Forms.Clipboard.GetImage();
            if (img == null) return;

            var hash = ComputeImageHash(img);
            if (IsDuplicate(hash)) return;

            lock (_stateLock)
            {
                _lastHash = hash;
                _lastHashTime = DateTime.Now;
            }

            var id = Guid.NewGuid().ToString("N")[..12];
            var imgPath = Path.Combine(_db.ImagesDir, $"{id}.png");
            var thumbPath = Path.Combine(_db.ThumbsDir, $"{id}.png");

            img.Save(imgPath, System.Drawing.Imaging.ImageFormat.Png);

            // 生成缩略图 → 写入磁盘 + 写入内存缓存
            try { CreateThumbnail(imgPath, thumbPath, 200); }
            catch { thumbPath = imgPath; }

            var fileInfo = new FileInfo(imgPath);
            var clip = new ClipItem
            {
                Id = id,
                Type = ClipType.Image,
                ImagePath = imgPath,
                ThumbPath = thumbPath,
                ContentHash = hash,
                ImageSize = (int)fileInfo.Length
            };
            _db.AddClip(clip);
            CleanupIfNeeded();
            OnNewClip?.Invoke(clip);
        }
    }

    private bool IsDuplicate(string hash)
    {
        // 用户刚删除的记录，避免重新添加（加锁保护共享集合读取）
        lock (_stateLock)
        {
            if (_recentlyDeleted.Contains(hash))
                return true;
            // 2秒内相同hash去重
            if (hash == _lastHash && (DateTime.Now - _lastHashTime).TotalSeconds < 2)
                return true;
        }
        // 数据库中去重
        return _db.GetContentHash(hash) != null;
    }

    /// <summary>记录已删除的 hash，防止剪贴板轮询重新添加</summary>
    public void RegisterDeletedHash(string hash)
    {
        lock (_stateLock) { _recentlyDeleted.Add(hash); }
    }

    private static string ComputeHash(string text) =>
        Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(text)));

    private static string ComputeImageHash(System.Drawing.Image img)
    {
        using var ms = new MemoryStream();
        img.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        return Convert.ToHexString(MD5.HashData(ms.ToArray()));
    }

    private void CreateThumbnail(string src, string dest, int size)
    {
        using var img = System.Drawing.Image.FromFile(src);
        var ratio = Math.Min((double)size / img.Width, (double)size / img.Height);
        var w = (int)(img.Width * ratio);
        var h = (int)(img.Height * ratio);
        using var thumb = new System.Drawing.Bitmap(w, h);
        using var g = System.Drawing.Graphics.FromImage(thumb);
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.DrawImage(img, 0, 0, w, h);
        thumb.Save(dest, System.Drawing.Imaging.ImageFormat.Png);

        // 写入内存缓存，后续 WebView2 请求直接走缓存，削减磁盘 IO
        try
        {
            var bytes = File.ReadAllBytes(dest);
            _thumbCache.Set(dest, bytes);
        }
        catch { /* 缓存写入失败不影响主流程 */ }
    }

    private DateTime _lastCleanup = DateTime.MinValue;
    private void CleanupIfNeeded()
    {
        // 5秒冷却
        if ((DateTime.Now - _lastCleanup).TotalSeconds < 5) return;
        _lastCleanup = DateTime.Now;

        var settings = _db.GetSettings();
        _db.CleanExpired(settings.RetentionDays);
        _db.CleanExcess(settings.MaxItems);
    }

    public void Dispose() => _timer.Dispose();
}
