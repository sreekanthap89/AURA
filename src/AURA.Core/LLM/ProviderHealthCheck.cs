using AURA.Core.Models;
using Serilog;

namespace AURA.Core.LLM;

/// <summary>
/// Monitors connectivity and latency for configured LLM providers.
/// </summary>
public sealed class ProviderHealthCheck : IDisposable
{
    private readonly AuraSettings _settings;
    private readonly Timer _timer;
    private bool _isLocalHealthy = false;

    public bool IsLocalHealthy => _isLocalHealthy;

    public ProviderHealthCheck(AuraSettings settings)
    {
        _settings = settings;
        
        // Ping every 60 seconds
        _timer = new Timer(async _ => await CheckHealthAsync(), null, TimeSpan.Zero, TimeSpan.FromSeconds(60));
    }

    private async Task CheckHealthAsync()
    {
        var localEndpoint = _settings.Llm.Primary.Endpoint;
        var wasHealthy = _isLocalHealthy;
        
        try
        {
            _isLocalHealthy = await LmStudioProvider.IsAvailableAsync(localEndpoint, timeoutMs: 3000);
            
            if (_isLocalHealthy && !wasHealthy)
            {
                Log.Information("LM Studio is now ONLINE at {Endpoint}", localEndpoint);
            }
            else if (!_isLocalHealthy && wasHealthy)
            {
                Log.Warning("LM Studio is OFFLINE or unreachable at {Endpoint}", localEndpoint);
            }
        }
        catch (Exception ex)
        {
            _isLocalHealthy = false;
            Log.Error(ex, "Error checking LM Studio health");
        }
    }

    public void Dispose()
    {
        _timer?.Dispose();
    }
}
