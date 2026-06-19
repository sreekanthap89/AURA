using System.Text.Json;
using Microsoft.Web.WebView2.Wpf;

namespace AURA.UI.Controls;

public enum AvatarState
{
    Idle,       // Spear
    Listening,  // Wave
    Thinking,   // Core
    Speaking,   // Pulse
    Executing,  // Core (amber)
    Error       // Red flash + shake
}

public class AvatarBridge
{
    private readonly WebView2 _webView;
    
    public AvatarBridge(WebView2 webView)
    {
        _webView = webView;
    }
    
    public async Task SetStateAsync(AvatarState state)
    {
        if (_webView.CoreWebView2 == null) return;
        await _webView.ExecuteScriptAsync($"if(window.aura) window.aura.setState('{state}')");
    }
    
    public async Task PulseAsync()
    {
        if (_webView.CoreWebView2 == null) return;
        await _webView.ExecuteScriptAsync("if(window.aura) window.aura.pulse()");
    }
    
    public async Task SetAudioLevelsAsync(float[] levels)
    {
        if (_webView.CoreWebView2 == null) return;
        var json = JsonSerializer.Serialize(levels);
        await _webView.ExecuteScriptAsync($"if(window.aura) window.aura.setAudioLevels({json})");
    }
    
    public async Task SetColorAsync(string hex, string hexAlt)
    {
        if (_webView.CoreWebView2 == null) return;
        await _webView.ExecuteScriptAsync($"if(window.aura) window.aura.setColors('{hex}', '{hexAlt}')");
    }
}
