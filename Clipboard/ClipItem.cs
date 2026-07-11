namespace ClipboardHistory.Models;

public enum ClipType { Text, Image }

public class ClipItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..12];
    public ClipType Type { get; set; }
    public string? Content { get; set; }       // 文字内容
    public string? ImagePath { get; set; }      // 原图路径
    public string? ThumbPath { get; set; }      // 缩略图路径
    public string? ContentHash { get; set; }    // 去重 hash
    public bool IsPinned { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public int CharCount { get; set; }
    public int ImageSize { get; set; }          // 图片字节数
}

public class AppSettings
{
    public int RetentionDays { get; set; } = 5;
    public int MaxItems { get; set; } = 200;
    public bool AutoStart { get; set; } = true;
    public string Hotkey { get; set; } = "Alt+V";
    public bool StartMinimized { get; set; } = true;
}
