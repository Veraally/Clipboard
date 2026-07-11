using System.Runtime.InteropServices;

namespace ClipboardHistory.Services;

public class HotkeyManager : IDisposable
{
    private const int MOD_ALT = 0x0001;
    private const int MOD_CONTROL = 0x0002;
    private const int MOD_SHIFT = 0x0004;
    private const int MOD_WIN = 0x0008;
    private const int WM_HOTKEY = 0x0312;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, int fsModifiers, int vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private readonly Form _form;
    private readonly int _hotkeyId = 9001;
    private bool _registered;

    public event Action? OnHotkey;

    public HotkeyManager(Form form)
    {
        _form = form;
    }

    public bool Register(string hotkey = "Alt+V")
    {
        var (modifiers, key) = ParseHotkey(hotkey);
        _registered = RegisterHotKey(_form.Handle, _hotkeyId, modifiers, key);
        return _registered;
    }

    public void HandleMessage(Message m)
    {
        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == _hotkeyId)
            OnHotkey?.Invoke();
    }

    private static (int modifiers, int key) ParseHotkey(string hotkey)
    {
        var parts = hotkey.Split('+');
        var mod = 0;
        var vk = 0;
        foreach (var part in parts)
        {
            switch (part.Trim().ToLower())
            {
                case "alt": mod |= MOD_ALT; break;
                case "ctrl": mod |= MOD_CONTROL; break;
                case "shift": mod |= MOD_SHIFT; break;
                case "win": mod |= MOD_WIN; break;
                default: vk = (int)Enum.Parse<Keys>(part.Trim()); break;
            }
        }
        return (mod, vk);
    }

    public void Dispose()
    {
        if (_registered) UnregisterHotKey(_form.Handle, _hotkeyId);
    }
}
