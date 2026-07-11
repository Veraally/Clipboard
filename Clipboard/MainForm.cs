using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
using ClipboardHistory.Models;
using ClipboardHistory.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ClipboardHistory;

public class MainForm : Form
{
    private WebView2 _webView = null!;
    private DatabaseService _db = null!;
    private ClipboardService _clipboard = null!;
    private TrayManager _tray = null!;
    private HotkeyManager _hotkey = null!;
    private ThumbnailCache _thumbCache = null!;

    public MainForm(bool startHidden = false)
    {
        Text = "剪贴板历史";
        Size = new Size(420, 680);
        MinimumSize = new Size(300, 400);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        // 默认靠右显示，留 20px 边距
        var screen = Screen.PrimaryScreen?.WorkingArea ?? Screen.FromControl(this).WorkingArea;
        Location = new Point(screen.Right - Size.Width - 20, (screen.Height - 680) / 2);
        BackColor = Color.White; // 白色基底，配合白色半透明 UI

        _db = new DatabaseService();
        _tray = new TrayManager(this);
        _hotkey = new HotkeyManager(this);
        _thumbCache = new ThumbnailCache(50); // 最多缓存 50 张缩略图
        _clipboard = new ClipboardService(_db, _thumbCache);

        // 窗口句柄创建后立即应用亚克力模糊
        HandleCreated += (_, _) => ApplyAcrylic();

        InitializeWebView();

        if (!startHidden)
            Load += (_, _) => Show();
    }

    /// <summary>应用窗口圆角 + Win10 圆角降级方案</summary>
    private void ApplyAcrylic()
    {
        try
        {
            // Win11 DWM 原生圆角
            int corner = 2; // DWMWCP_ROUND
            DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));

            // Win10 圆角 fallback: SetWindowRgn
            if (Environment.OSVersion.Version.Build < 22000)
                ApplyRoundedRegion();
        }
        catch { /* 静默降级 */ }
    }

    /// <summary>Win10 圆角 — 用 SetWindowRgn 裁剪窗口四角</summary>
    private void ApplyRoundedRegion()
    {
        try
        {
            var r = 16; // 圆角半径
            var region = CreateRoundRectRgn(0, 0, Width + 1, Height + 1, r, r);
            SetWindowRgn(Handle, region, true);
        }
        catch { }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        // Win10 圆角在窗口大小变化时重绘
        if (Environment.OSVersion.Version.Build < 22000)
            ApplyRoundedRegion();
    }

    private async void InitializeWebView()
    {
        _webView = new WebView2 { Dock = DockStyle.Fill };
        Controls.Add(_webView);

        try
        {
            // 启用 WebView2 透明背景支持
            var options = new CoreWebView2EnvironmentOptions();
            options.AdditionalBrowserArguments = "--enable-features=msWebView2TransparentBackground";
            var env = await CoreWebView2Environment.CreateAsync(null, null, options);
            await _webView.EnsureCoreWebView2Async(env);

            // 设为透明，让 DWM 亚克力模糊穿透 WebView2
            _webView.DefaultBackgroundColor = Color.Transparent;

            _webView.CoreWebView2.Settings.IsScriptEnabled = true;
            _webView.CoreWebView2.Settings.AreDefaultScriptDialogsEnabled = false;
            _webView.CoreWebView2.Settings.IsWebMessageEnabled = true;

            // 映射虚拟主机 → 允许 WebView2 加载本地图片文件（file:// 协议被默认禁止）
            var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClipboardHistory");
            _webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "local-files", dataDir, CoreWebView2HostResourceAccessKind.Allow);

            // 注册缩略图请求拦截器 → 命中缓存则直接返回内存数据，削减磁盘 IO
            _webView.CoreWebView2.AddWebResourceRequestedFilter(
                "http://local-files/thumbnails/*", CoreWebView2WebResourceContext.All);
            _webView.CoreWebView2.WebResourceRequested += (_, args) =>
            {
                var uri = args.Request.Uri;
                if (_thumbCache.TryGetValue(uri, out var cached) && cached != null)
                {
                    using var ms = new MemoryStream(cached);
                    args.Response = _webView.CoreWebView2.Environment.CreateWebResourceResponse(
                        ms, 200, "OK", "Content-Type: image/png\r\n");
                }
                // 缓存未命中 → WebView2 自动降级走虚拟主机映射从磁盘读取
            };

            // 注册 C# 对象供 JS 调用 → 实现窗口拖动
            _webView.CoreWebView2.AddHostObjectToScript("bridge", new BridgeObject(this));

            _webView.CoreWebView2.WebMessageReceived += OnWebMessage;

            var htmlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "index.html");
            if (File.Exists(htmlPath))
            {
                var html = File.ReadAllText(htmlPath);
                _webView.CoreWebView2.NavigateToString(html);
            }
            else
                _webView.CoreWebView2.NavigateToString(GetEmbeddedHtml());

            _hotkey.Register("Alt+V");
            _hotkey.OnHotkey += ToggleVisibility;

            _clipboard.OnNewClip += clip =>
            {
                var json = JsonConvert.SerializeObject(new { type = "newClip", data = ClipToDict(clip) });
                _webView.CoreWebView2?.PostWebMessageAsJson(json);
            };

            FormClosing += (_, e) =>
            {
                if (e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    Hide();
                }
            };

            _clipboard.Start();

            var settings = _db.GetSettings();
            _db.CleanExpired(settings.RetentionDays);
            _db.CleanExcess(settings.MaxItems);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"WebView2 初始化失败: {ex.Message}\n\n请确保系统已安装 WebView2 Runtime。",
                "启动失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _tray.Exit();
        }
    }

    private void ToggleVisibility()
    {
        if (Visible && WindowState != FormWindowState.Minimized)
            Hide();
        else
            _tray.ShowForm();
    }

    private void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            var raw = e.TryGetWebMessageAsString();
            if (string.IsNullOrEmpty(raw)) return;
            var msg = JsonConvert.DeserializeObject<JObject>(raw);
            if (msg == null) return;
            var action = msg["action"]?.ToString();

            switch (action)
            {
                case "getClips":
                    {
                        var offset = msg["offset"]?.Value<int>() ?? 0;
                        var limit = msg["limit"]?.Value<int>() ?? 50;
                        var search = msg["search"]?.ToString();
                        var clips = _db.GetClips(offset, limit, search);
                        var total = _db.GetClipCount(search);
                        SendToJs("clipsResult", new { clips = clips.Select(ClipToDict), total, offset, limit });
                    }
                    break;
                case "deleteClip":
                    {
                        var id = msg["id"]?.ToString();
                        if (id != null)
                        {
                            var clip = _db.GetClip(id);
                            // 同步清理缩略图内存缓存
                            if (clip?.ThumbPath != null)
                                _thumbCache.Remove(clip.ThumbPath);
                            _db.DeleteClip(id);
                            // 记录已删除 hash，防止剪贴板轮询重新添加
                            if (clip?.ContentHash != null)
                                _clipboard.RegisterDeletedHash(clip.ContentHash);
                        }
                        SendToJs("clipDeleted", new { id });
                    }
                    break;
                case "pinClip":
                    {
                        var id = msg["id"]?.ToString();
                        if (id != null) _db.TogglePin(id);
                        var updated = _db.GetClip(id!);
                        if (updated != null) SendToJs("clipUpdated", ClipToDict(updated));
                    }
                    break;
                case "copyToClipboard":
                    {
                        var id = msg["id"]?.ToString();
                        var clip = id != null ? _db.GetClip(id) : null;
                        if (clip != null)
                        {
                            if (clip.Type == ClipType.Text && clip.Content != null)
                                Clipboard.SetText(clip.Content);
                            else if (clip.Type == ClipType.Image && clip.ImagePath != null
                                     && File.Exists(clip.ImagePath))
                            {
                                using var img = Image.FromFile(clip.ImagePath);
                                Clipboard.SetImage(img);
                            }
                        }
                    }
                    break;
                case "getSettings":
                    SendToJs("settingsResult", _db.GetSettings());
                    break;
                case "saveSettings":
                    {
                        var s = new AppSettings
                        {
                            RetentionDays = msg["retentionDays"]?.Value<int>() ?? 5,
                            MaxItems = msg["maxItems"]?.Value<int>() ?? 200,
                            AutoStart = msg["autoStart"]?.Value<bool>() ?? true,
                            Hotkey = msg["hotkey"]?.ToString() ?? "Alt+V",
                            StartMinimized = msg["startMinimized"]?.Value<bool>() ?? true
                        };
                        _db.SaveSettings(s);
                        AutoStart.SetEnabled(s.AutoStart);
                        _db.CleanExpired(s.RetentionDays);
                        _db.CleanExcess(s.MaxItems);
                        SendToJs("settingsSaved", s);
                    }
                    break;
                case "minimizeWindow":
                    Invoke(() => WindowState = FormWindowState.Minimized);
                    break;
                case "closeWindow":
                    Invoke(() => Hide());
                    break;
            }
        }
        catch (Exception ex)
        {
            try
            {
                File.AppendAllText(Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "ClipboardHistory", "debug.log"),
                    $"[ERR] OnWebMessage: {ex.Message}\n");
            }
            catch { }
        }
    }

    private void SendToJs(string type, object data)
    {
        var json = JsonConvert.SerializeObject(new { type, data });
        _webView.CoreWebView2?.PostWebMessageAsJson(json);
    }

    private Dictionary<string, object?> ClipToDict(ClipItem c)
    {
        // 把本地绝对路径转为虚拟主机 URL（WebView2 禁止 file:// 协议）
        var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClipboardHistory");
        string? imageUrl = null, thumbUrl = null;
        if (c.ImagePath != null)
            imageUrl = "http://local-files/" + Path.GetRelativePath(dataDir, c.ImagePath).Replace('\\', '/');
        if (c.ThumbPath != null)
            thumbUrl = "http://local-files/" + Path.GetRelativePath(dataDir, c.ThumbPath).Replace('\\', '/');

        return new Dictionary<string, object?>
        {
            ["id"] = c.Id,
            ["type"] = c.Type == ClipType.Text ? "text" : "image",
            ["content"] = c.Content,
            ["imagePath"] = c.ImagePath,
            ["thumbPath"] = c.ThumbPath,
            ["imageUrl"] = imageUrl,
            ["thumbUrl"] = thumbUrl,
            ["isPinned"] = c.IsPinned,
            ["createdAt"] = c.CreatedAt.ToString("O"),
            ["charCount"] = c.CharCount,
            ["imageSize"] = c.ImageSize
        };
    }

    // 让无边框窗口支持任务栏点击最小化/恢复
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.Style |= 0x20000; // WS_MINIMIZEBOX
            return cp;
        }
    }

    // === 窗口拖动 + 缩放 (WM_NCHITTEST) ===
    private const int HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14;
    private const int HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17, HTCLIENT = 1;
    private const int BORDER = 6;

    protected override void WndProc(ref Message m)
    {
        _hotkey?.HandleMessage(m);

        const int WM_NCHITTEST = 0x84;
        if (m.Msg == WM_NCHITTEST)
        {
            var pt = PointToClient(new Point(m.LParam.ToInt32() & 0xFFFF, (m.LParam.ToInt32() >> 16) & 0xFFFF));
            var w = ClientSize.Width;
            var h = ClientSize.Height;

            if (pt.Y < BORDER && pt.X < BORDER)           { m.Result = (IntPtr)HTTOPLEFT; return; }
            if (pt.Y < BORDER && pt.X > w - BORDER)       { m.Result = (IntPtr)HTTOPRIGHT; return; }
            if (pt.Y > h - BORDER && pt.X < BORDER)       { m.Result = (IntPtr)HTBOTTOMLEFT; return; }
            if (pt.Y > h - BORDER && pt.X > w - BORDER)   { m.Result = (IntPtr)HTBOTTOMRIGHT; return; }
            if (pt.Y < BORDER)                            { m.Result = (IntPtr)HTTOP; return; }
            if (pt.Y > h - BORDER)                        { m.Result = (IntPtr)HTBOTTOM; return; }
            if (pt.X < BORDER)                            { m.Result = (IntPtr)HTLEFT; return; }
            if (pt.X > w - BORDER)                        { m.Result = (IntPtr)HTRIGHT; return; }
        }

        base.WndProc(ref m);
    }

    // === JS 可调用的桥接对象 ===
    [ClassInterface(ClassInterfaceType.AutoDual)]
    [ComVisible(true)]
    public class BridgeObject
    {
        private readonly Form _form;
        public BridgeObject(Form form) { _form = form; }

        public void startDrag()
        {
            _form.BeginInvoke(() =>
            {
                NativeMethods.ReleaseCapture();
                NativeMethods.SendMessage(_form.Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
            });
        }

        public void beginResize(string edge)
        {
            _form.BeginInvoke(() =>
            {
                int ht = edge switch
                {
                    "left" => 10, "right" => 11, "top" => 12, "topleft" => 13,
                    "topright" => 14, "bottom" => 15, "bottomleft" => 16, "bottomright" => 17,
                    _ => 2
                };
                NativeMethods.ReleaseCapture();
                NativeMethods.SendMessage(_form.Handle, 0xA1, (IntPtr)ht, IntPtr.Zero);
            });
        }

        public void minimize() => _form.BeginInvoke(() => _form.WindowState = FormWindowState.Minimized);
        public void close() => _form.BeginInvoke(() => _form.Hide());
    }

    private static string GetEmbeddedHtml() =>
        "<!DOCTYPE html><html><body style='font-family:sans-serif;display:flex;justify-content:center;align-items:center;height:100vh;background:#F5F7FA;color:#1E293B'><div style='text-align:center'><h2>⚠️ 前端文件缺失</h2><p>wwwroot/index.html 未找到</p></div></body></html>";

    private static class NativeMethods
    {
        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    }

    // === DWM 亚克力/毛玻璃 ===
    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int pvAttr, int cbAttr);

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hWnd, ref MARGINS margins);

    [StructLayout(LayoutKind.Sequential)]
    private struct MARGINS
    {
        public int leftWidth, rightWidth, topHeight, bottomHeight;
    }

    // === Win10 圆角 fallback ===
    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateRoundRectRgn(int x1, int y1, int x2, int y2, int w, int h);

    [DllImport("user32.dll")]
    private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool bRedraw);
}
