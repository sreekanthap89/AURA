using System.Diagnostics.CodeAnalysis;
using AURA.Core.LLM;
using AURA.Core.Models;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Services;
using Serilog;

namespace AURA.Core.Agent;

/// <summary>
/// Smart router that dynamically switches between Local LM Studio and Cloud Fallbacks.
/// </summary>
public sealed class LlmRouter : IAIServiceSelector
{
    private readonly AuraSettings _settings;
    private readonly ProviderHealthCheck _healthCheck;
    
    public LlmRouter(AuraSettings settings, ProviderHealthCheck healthCheck)
    {
        _settings = settings;
        _healthCheck = healthCheck;
    }

    public bool TrySelectAIService<T>(
        Kernel kernel, 
        KernelFunction function, 
        KernelArguments arguments, 
        [NotNullWhen(true)] out T? service, 
        out PromptExecutionSettings? serviceSettings) where T : class, IAIService
    {
        service = null;
        serviceSettings = null;

        var services = kernel.GetAllServices<T>().ToList();
        if (services.Count == 0) return false;

        var localService = services.FirstOrDefault(s => s.Attributes.TryGetValue("ServiceId", out var id) && (id as string) == "lm-studio-local");
        var cloudServices = services.Where(s => s.Attributes.TryGetValue("ServiceId", out var id) && (id as string)?.StartsWith("cloud-") == true).ToList();

        var policy = _settings.Llm.EscalationPolicy.ToLowerInvariant();

        if (policy == "always-cloud" && cloudServices.Any())
        {
            service = cloudServices.First();
        }
        else if (policy == "always-local" && localService != null)
        {
            service = localService;
        }
        else // "auto"
        {
            // Try local first, if healthy.
            if (localService != null && _healthCheck.IsLocalHealthy)
            {
                service = localService;
            }
            else if (cloudServices.Any())
            {
                Log.Information("Escalating to cloud provider. Local is {Status}", _healthCheck.IsLocalHealthy ? "Healthy" : "Offline");
                service = cloudServices.First(); // Try the first available cloud provider
            }
        }

        // Fallback if the selected didn't work out
        service ??= services.First();

        serviceSettings = new PromptExecutionSettings();
        
        return service != null;
    }
}
