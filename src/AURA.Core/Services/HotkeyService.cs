using System.Runtime.InteropServices;
using Serilog;

namespace AURA.Core.Services;

/// <summary>
/// Registers a global system hotkey (e.g. Ctrl+Space) to toggle the AURA interface.
/// </summary>
public sealed class HotkeyService : IDisposable
{
    // P/Invoke
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public const int HOTKEY_ID = 9000;

    // Modifiers
    public const uint MOD_NONE = 0x0000;
    public const uint MOD_ALT = 0x0001;
    public const uint MOD_CONTROL = 0x0002;
    public const uint MOD_SHIFT = 0x0004;
    public const uint MOD_WIN = 0x0008;

    // Key
    public const uint VK_SPACE = 0x20;

    private readonly IntPtr _hWnd;
    private bool _registered;

    public event Action? HotkeyPressed;

    public HotkeyService(IntPtr hWnd)
    {
        _hWnd = hWnd;
    }

    public bool Register(string hotkeyString)
    {
        // Simple parser for "Ctrl+Space"
        uint modifiers = MOD_NONE;
        uint key = 0;

        var parts = hotkeyString.ToUpperInvariant().Split('+');
        foreach (var p in parts)
        {
            switch (p.Trim())
            {
                case "CTRL": modifiers |= MOD_CONTROL; break;
                case "ALT": modifiers |= MOD_ALT; break;
                case "SHIFT": modifiers |= MOD_SHIFT; break;
                case "WIN": modifiers |= MOD_WIN; break;
                case "SPACE": key = VK_SPACE; break;
                default:
                    if (p.Length == 1) key = p[0];
                    break;
            }
        }

        if (key == 0)
        {
            Log.Warning("Failed to parse hotkey: {Hotkey}", hotkeyString);
            return false;
        }

        _registered = RegisterHotKey(_hWnd, HOTKEY_ID, modifiers, key);
        if (_registered)
        {
            Log.Information("Registered global hotkey: {Hotkey}", hotkeyString);
        }
        else
        {
            Log.Error("Failed to register hotkey: {Hotkey} (Error: {Error})", hotkeyString, Marshal.GetLastWin32Error());
        }

        return _registered;
    }

    public IntPtr HandleWindowMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WM_HOTKEY = 0x0312;
        if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
        {
            HotkeyPressed?.Invoke();
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_registered)
        {
            UnregisterHotKey(_hWnd, HOTKEY_ID);
            _registered = false;
        }
    }
}
