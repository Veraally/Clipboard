namespace ClipboardHistory.Services;

public class TrayManager : IDisposable
{
    private readonly NotifyIcon _tray;
    private readonly Form _mainForm;

    public TrayManager(Form mainForm)
    {
        _mainForm = mainForm;

        // 绘制匹配玻璃风格的剪贴板图标
        var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
        g.Clear(Color.Transparent);

        // 剪贴板主体 — 圆角矩形，半透明白色玻璃感
        using var bodyBrush = new SolidBrush(Color.FromArgb(220, 225, 235));
        g.FillRectangle(bodyBrush, 7, 10, 20, 20);

        // 剪贴板上沿金属夹
        using var clipBrush = new SolidBrush(Color.FromArgb(140, 145, 160));
        g.FillRectangle(clipBrush, 12, 6, 10, 6);

        // 纸张线条
        using var linePen = new Pen(Color.FromArgb(170, 175, 190), 1.5f);
        g.DrawLine(linePen, 11, 15, 21, 15);
        g.DrawLine(linePen, 11, 19, 21, 19);
        g.DrawLine(linePen, 11, 23, 18, 23);

        var icon = Icon.FromHandle(bmp.GetHicon());

        _tray = new NotifyIcon
        {
            Icon = icon,
            Text = "剪贴板历史",
            Visible = true
        };

        _tray.DoubleClick += (_, _) => ShowForm();
        _tray.ContextMenuStrip = new ContextMenuStrip();
        _tray.ContextMenuStrip.Items.Add("显示窗口", null, (_, _) => ShowForm());
        _tray.ContextMenuStrip.Items.Add(new ToolStripSeparator());
        _tray.ContextMenuStrip.Items.Add("退出", null, (_, _) => Exit());
    }

    public void ShowForm()
    {
        _mainForm.Show();
        _mainForm.WindowState = FormWindowState.Normal;
        _mainForm.Activate();
    }

    public void HideForm()
    {
        _mainForm.Hide();
    }

    public void Exit()
    {
        _tray.Visible = false;
        System.Windows.Forms.Application.Exit();
    }

    public void SetTooltip(string text) => _tray.Text = text;

    public void Dispose() => _tray.Dispose();
}
