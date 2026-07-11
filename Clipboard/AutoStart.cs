using Microsoft.Win32;

namespace ClipboardHistory.Services;

public static class AutoStart
{
    private const string AppName = "ClipboardHistory";

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Run", false);
        return key?.GetValue(AppName) != null;
    }

    public static void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Run", true);
        if (key == null) return;

        if (enabled)
        {
            var exePath = Environment.ProcessPath ?? Application.ExecutablePath;
            key.SetValue(AppName, $"\"{exePath}\" --hidden");
        }
        else
            key.DeleteValue(AppName, false);
    }
}
