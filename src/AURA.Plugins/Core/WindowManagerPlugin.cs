using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.SemanticKernel;
using Serilog;

namespace AURA.Plugins.Core;

public class WindowManagerPlugin
{
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    private const int SW_MINIMIZE = 6;
    private const int SW_RESTORE = 9;

    [KernelFunction, Description("Lists all currently open and visible application windows on the desktop.")]
    public string ListOpenWindows()
    {
        Log.Information("WindowManagerPlugin: Listing open windows");
        var windows = new List<string>();

        EnumWindows((hWnd, lParam) =>
        {
            if (IsWindowVisible(hWnd))
            {
                var sb = new StringBuilder(256);
                if (GetWindowText(hWnd, sb, sb.Capacity) > 0)
                {
                    windows.Add($"- {sb.ToString()} (Handle: {hWnd})");
                }
            }
            return true;
        }, IntPtr.Zero);

        return "Open Windows:\n" + string.Join("\n", windows);
    }

    [KernelFunction, Description("Brings a specific window to the foreground by its partial title.")]
    public string BringWindowToFront([Description("The partial title of the window to bring to the front")] string windowTitle)
    {
        Log.Information("WindowManagerPlugin: Bringing window '{WindowTitle}' to front", windowTitle);
        IntPtr targetHWnd = FindWindowByTitle(windowTitle);

        if (targetHWnd != IntPtr.Zero)
        {
            ShowWindow(targetHWnd, SW_RESTORE);
            SetForegroundWindow(targetHWnd);
            return $"Successfully brought window containing '{windowTitle}' to the front.";
        }

        return $"Could not find any visible window containing '{windowTitle}'.";
    }

    [KernelFunction, Description("Minimizes a specific window by its partial title.")]
    public string MinimizeWindow([Description("The partial title of the window to minimize")] string windowTitle)
    {
        Log.Information("WindowManagerPlugin: Minimizing window '{WindowTitle}'", windowTitle);
        IntPtr targetHWnd = FindWindowByTitle(windowTitle);

        if (targetHWnd != IntPtr.Zero)
        {
            ShowWindow(targetHWnd, SW_MINIMIZE);
            return $"Successfully minimized window containing '{windowTitle}'.";
        }

        return $"Could not find any visible window containing '{windowTitle}'.";
    }

    private IntPtr FindWindowByTitle(string titleSubstring)
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows((hWnd, lParam) =>
        {
            if (IsWindowVisible(hWnd))
            {
                var sb = new StringBuilder(256);
                if (GetWindowText(hWnd, sb, sb.Capacity) > 0)
                {
                    if (sb.ToString().Contains(titleSubstring, StringComparison.OrdinalIgnoreCase))
                    {
                        found = hWnd;
                        return false; // stop enumeration
                    }
                }
            }
            return true;
        }, IntPtr.Zero);

        return found;
    }
}
