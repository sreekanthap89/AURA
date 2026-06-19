using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Microsoft.SemanticKernel;
using Serilog;

namespace AURA.Plugins.Core;

public class ScreenCapturePlugin
{
    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    private const int SM_XVIRTUALSCREEN = 76;
    private const int SM_YVIRTUALSCREEN = 77;
    private const int SM_CXVIRTUALSCREEN = 78;
    private const int SM_CYVIRTUALSCREEN = 79;

    [KernelFunction, Description("Captures a screenshot of the user's current screens and returns the saved file path. Use this to see what is currently on the screen.")]
    public Task<string> CaptureScreenAsync()
    {
        return Task.Run(() =>
        {
            try
            {
                Log.Information("ScreenCapturePlugin: Screen capture requested by LLM.");

                int x = GetSystemMetrics(SM_XVIRTUALSCREEN);
                int y = GetSystemMetrics(SM_YVIRTUALSCREEN);
                int width = GetSystemMetrics(SM_CXVIRTUALSCREEN);
                int height = GetSystemMetrics(SM_CYVIRTUALSCREEN);

                using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                using var graphics = Graphics.FromImage(bitmap);
                
                graphics.CopyFromScreen(x, y, 0, 0, new Size(width, height), CopyPixelOperation.SourceCopy);

                var dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "aura_data", "captures");
                Directory.CreateDirectory(dir);
                var filePath = Path.Combine(dir, $"screenshot_{DateTime.Now:yyyyMMdd_HHmmss}.png");
                
                bitmap.Save(filePath, ImageFormat.Png);
                Log.Information("Screen captured and saved to {FilePath}", filePath);
                
                return $"Screen successfully captured and saved to: {filePath}";
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to capture screen.");
                return $"Failed to capture screen: {ex.Message}";
            }
        });
    }
}
