using Microsoft.Data.Sqlite;
using ClipboardHistory.Models;

namespace ClipboardHistory.Services;

public class DatabaseService
{
    private readonly string _dbPath;
    private readonly string _dataDir;

    public DatabaseService()
    {
        _dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ClipboardHistory");
        Directory.CreateDirectory(_dataDir);
        Directory.CreateDirectory(Path.Combine(_dataDir, "images"));
        Directory.CreateDirectory(Path.Combine(_dataDir, "thumbnails"));
        _dbPath = Path.Combine(_dataDir, "data.db");
        Initialize();
    }

    public string ImagesDir => Path.Combine(_dataDir, "images");
    public string ThumbsDir => Path.Combine(_dataDir, "thumbnails");

    private void Initialize()
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();

        var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS clips (
                id TEXT PRIMARY KEY,
                type INTEGER NOT NULL,
                content TEXT,
                image_path TEXT,
                thumb_path TEXT,
                content_hash TEXT,
                is_pinned INTEGER DEFAULT 0,
                created_at TEXT NOT NULL,
                char_count INTEGER DEFAULT 0,
                image_size INTEGER DEFAULT 0
            );
            CREATE INDEX IF NOT EXISTS idx_clips_created ON clips(created_at DESC);
            CREATE INDEX IF NOT EXISTS idx_clips_pinned ON clips(is_pinned);

            CREATE TABLE IF NOT EXISTS settings (
                key TEXT PRIMARY KEY,
                value TEXT NOT NULL
            );
        ";
        cmd.ExecuteNonQuery();
        conn.Close();
    }

    public string AddClip(ClipItem clip)
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO clips (id, type, content, image_path, thumb_path, content_hash,
                               is_pinned, created_at, char_count, image_size)
            VALUES (@id, @type, @content, @ipath, @tpath, @hash,
                    @pin, @time, @chars, @size)";
        cmd.Parameters.AddWithValue("@id", clip.Id);
        cmd.Parameters.AddWithValue("@type", (int)clip.Type);
        cmd.Parameters.AddWithValue("@content", (object?)clip.Content ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ipath", (object?)clip.ImagePath ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@tpath", (object?)clip.ThumbPath ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@hash", (object?)clip.ContentHash ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@pin", clip.IsPinned ? 1 : 0);
        cmd.Parameters.AddWithValue("@time", clip.CreatedAt.ToString("O"));
        cmd.Parameters.AddWithValue("@chars", clip.CharCount);
        cmd.Parameters.AddWithValue("@size", clip.ImageSize);
        cmd.ExecuteNonQuery();
        conn.Close();
        return clip.Id;
    }

    public List<ClipItem> GetClips(int offset = 0, int limit = 50, string? search = null)
    {
        var clips = new List<ClipItem>();
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();

        var where = "1=1";
        if (!string.IsNullOrWhiteSpace(search))
        {
            where = "content LIKE @search";
            cmd.Parameters.AddWithValue("@search", $"%{search}%");
        }

        cmd.CommandText = $@"
            SELECT id, type, content, image_path, thumb_path, content_hash,
                   is_pinned, created_at, char_count, image_size
            FROM clips WHERE {where}
            ORDER BY is_pinned DESC, created_at DESC
            LIMIT @limit OFFSET @offset";
        cmd.Parameters.AddWithValue("@limit", limit);
        cmd.Parameters.AddWithValue("@offset", offset);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            clips.Add(ReadClip(reader));
        conn.Close();
        return clips;
    }

    public int GetClipCount(string? search = null)
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        if (!string.IsNullOrWhiteSpace(search))
        {
            cmd.CommandText = "SELECT COUNT(*) FROM clips WHERE content LIKE @s";
            cmd.Parameters.AddWithValue("@s", $"%{search}%");
        }
        else
            cmd.CommandText = "SELECT COUNT(*) FROM clips";
        var result = cmd.ExecuteScalar();
        conn.Close();
        return Convert.ToInt32(result);
    }

    public bool DeleteClip(string id)
    {
        // 先读取记录（事务外）
        var clip = GetClip(id);

        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        using var tx = conn.BeginTransaction();
        try
        {
            var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM clips WHERE id = @id";
            cmd.Parameters.AddWithValue("@id", id);
            var affected = cmd.ExecuteNonQuery();
            tx.Commit();

            // 数据库删除成功后，再清理图片文件（文件 IO 不回滚，但数据库已提交）
            if (clip != null && affected > 0)
            {
                if (clip.ImagePath != null && File.Exists(clip.ImagePath))
                    try { File.Delete(clip.ImagePath); } catch { }
                if (clip.ThumbPath != null && File.Exists(clip.ThumbPath))
                    try { File.Delete(clip.ThumbPath); } catch { }
            }

            conn.Close();
            return affected > 0;
        }
        catch
        {
            tx.Rollback();
            conn.Close();
            throw;
        }
    }

    public bool TogglePin(string id)
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE clips SET is_pinned = 1 - is_pinned WHERE id = @id";
        cmd.Parameters.AddWithValue("@id", id);
        var affected = cmd.ExecuteNonQuery();
        conn.Close();
        return affected > 0;
    }

    public ClipItem? GetClip(string id)
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM clips WHERE id = @id";
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        ClipItem? result = reader.Read() ? ReadClip(reader) : null;
        conn.Close();
        return result;
    }

    public string? GetContentHash(string hash)
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id FROM clips WHERE content_hash = @h LIMIT 1";
        cmd.Parameters.AddWithValue("@h", hash);
        var result = cmd.ExecuteScalar();
        conn.Close();
        return result as string;
    }

    public AppSettings GetSettings()
    {
        var settings = new AppSettings();
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT key, value FROM settings";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var key = reader.GetString(0);
            var val = reader.GetString(1);
            switch (key)
            {
                case "retention_days": settings.RetentionDays = int.Parse(val); break;
                case "max_items": settings.MaxItems = int.Parse(val); break;
                case "auto_start": settings.AutoStart = val == "1"; break;
                case "hotkey": settings.Hotkey = val; break;
                case "start_minimized": settings.StartMinimized = val == "1"; break;
            }
        }
        conn.Close();
        return settings;
    }

    public void SaveSettings(AppSettings s)
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT OR REPLACE INTO settings (key, value) VALUES
            ('retention_days', @rd), ('max_items', @mi),
            ('auto_start', @as), ('hotkey', @hk),
            ('start_minimized', @sm)";
        cmd.Parameters.AddWithValue("@rd", s.RetentionDays.ToString());
        cmd.Parameters.AddWithValue("@mi", s.MaxItems.ToString());
        cmd.Parameters.AddWithValue("@as", s.AutoStart ? "1" : "0");
        cmd.Parameters.AddWithValue("@hk", s.Hotkey);
        cmd.Parameters.AddWithValue("@sm", s.StartMinimized ? "1" : "0");
        cmd.ExecuteNonQuery();
        conn.Close();
    }

    public int CleanExpired(int retentionDays)
    {
        var cutoff = DateTime.Now.AddDays(-retentionDays).ToString("O");
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        using var tx = conn.BeginTransaction();
        try
        {
            // 先查出待清理的图片路径
            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT image_path, thumb_path FROM clips WHERE is_pinned = 0 AND created_at < @cutoff";
            cmd.Parameters.AddWithValue("@cutoff", cutoff);
            var paths = new List<(string?, string?)>();
            using (var reader = cmd.ExecuteReader())
                while (reader.Read())
                    paths.Add((reader.IsDBNull(0) ? null : reader.GetString(0),
                               reader.IsDBNull(1) ? null : reader.GetString(1)));

            // 数据库删除
            cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM clips WHERE is_pinned = 0 AND created_at < @cutoff";
            cmd.Parameters.AddWithValue("@cutoff", cutoff);
            var deleted = cmd.ExecuteNonQuery();
            tx.Commit();

            // 事务提交成功后，清理磁盘文件（文件 IO 不回滚，但此时数据库已确认删除）
            foreach (var (img, thumb) in paths)
            {
                DeleteFileIfExists(img);
                DeleteFileIfExists(thumb);
            }

            conn.Close();
            return deleted;
        }
        catch
        {
            tx.Rollback();
            conn.Close();
            throw;
        }
    }

    public int CleanExcess(int maxItems)
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        using var tx = conn.BeginTransaction();
        try
        {
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT image_path, thumb_path FROM clips
                WHERE is_pinned = 0 AND id NOT IN (
                    SELECT id FROM clips ORDER BY is_pinned DESC, created_at DESC LIMIT @max
                )";
            cmd.Parameters.AddWithValue("@max", maxItems);
            var paths = new List<(string?, string?)>();
            using (var reader = cmd.ExecuteReader())
                while (reader.Read())
                    paths.Add((reader.IsDBNull(0) ? null : reader.GetString(0),
                               reader.IsDBNull(1) ? null : reader.GetString(1)));

            cmd = conn.CreateCommand();
            cmd.CommandText = @"
                DELETE FROM clips WHERE is_pinned = 0 AND id NOT IN (
                    SELECT id FROM clips ORDER BY is_pinned DESC, created_at DESC LIMIT @max
                )";
            cmd.Parameters.AddWithValue("@max", maxItems);
            var deleted = cmd.ExecuteNonQuery();
            tx.Commit();

            // 事务提交成功后，清理磁盘文件
            foreach (var (img, thumb) in paths)
            {
                DeleteFileIfExists(img);
                DeleteFileIfExists(thumb);
            }

            conn.Close();
            return deleted;
        }
        catch
        {
            tx.Rollback();
            conn.Close();
            throw;
        }
    }

    private static ClipItem ReadClip(SqliteDataReader r) => new()
    {
        Id = r.GetString(0),
        Type = (ClipType)r.GetInt32(1),
        Content = r.IsDBNull(2) ? null : r.GetString(2),
        ImagePath = r.IsDBNull(3) ? null : r.GetString(3),
        ThumbPath = r.IsDBNull(4) ? null : r.GetString(4),
        ContentHash = r.IsDBNull(5) ? null : r.GetString(5),
        IsPinned = r.GetInt32(6) == 1,
        CreatedAt = DateTime.Parse(r.GetString(7)),
        CharCount = r.GetInt32(8),
        ImageSize = r.GetInt32(9)
    };

    private static void DeleteFileIfExists(string? path)
    {
        if (path != null && File.Exists(path))
            try { File.Delete(path); } catch { }
    }
}
