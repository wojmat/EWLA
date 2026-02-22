using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Ewla.Platform.Windows;

public class HotkeyService : IDisposable
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 9000;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;
    private const uint ModAlt = 0x0001;
    private const uint ModNoRepeat = 0x4000;

    private IntPtr _windowHandle;
    private HwndSource? _source;

    public event EventHandler? HotkeyPressed;

    public bool Register(IntPtr windowHandle, string hotkeyString)
    {
        _windowHandle = windowHandle;
        _source = HwndSource.FromHwnd(windowHandle);
        _source?.AddHook(HwndHook);

        var (modifiers, key) = ParseHotkey(hotkeyString);
        return RegisterHotKey(_windowHandle, HotkeyId, modifiers | ModNoRepeat, key);
    }

    public void Unregister()
    {
        _source?.RemoveHook(HwndHook);
        UnregisterHotKey(_windowHandle, HotkeyId);
    }

    private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            HotkeyPressed?.Invoke(this, EventArgs.Empty);
            handled = true;
        }

        return IntPtr.Zero;
    }

    private static (uint modifiers, uint vk) ParseHotkey(string hotkeyString)
    {
        uint modifiers = 0;
        uint vk = 0;

        var parts = hotkeyString.Split('+', StringSplitOptions.TrimEntries);
        foreach (var part in parts)
        {
            switch (part.ToUpperInvariant())
            {
                case "CTRL":
                case "CONTROL":
                    modifiers |= ModControl;
                    break;
                case "SHIFT":
                    modifiers |= ModShift;
                    break;
                case "ALT":
                    modifiers |= ModAlt;
                    break;
                default:
                    if (part.Length == 1)
                    {
                        vk = (uint)char.ToUpperInvariant(part[0]);
                    }
                    else if (Enum.TryParse<ConsoleKey>(part, true, out var consoleKey))
                    {
                        vk = (uint)consoleKey;
                    }

                    break;
            }
        }

        return (modifiers, vk);
    }

    public void Dispose()
    {
        Unregister();
        _source?.Dispose();
    }
}
