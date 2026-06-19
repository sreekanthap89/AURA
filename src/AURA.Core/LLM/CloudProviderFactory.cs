using AURA.Core.Models;
using Microsoft.SemanticKernel;
using Serilog;

namespace AURA.Core.LLM;

/// <summary>
/// Registers cloud LLM providers (OpenAI, Gemini, Claude) as fallback services.
/// Only registers providers with non-empty API keys.
/// </summary>
public static class CloudProviderFactory
{
    public static IKernelBuilder AddCloudProviders(this IKernelBuilder builder, List<LlmProviderConfig> providers)
    {
        foreach (var config in providers)
        {
            if (string.IsNullOrWhiteSpace(config.ApiKey))
            {
                Log.Information("Skipping {Provider} — no API key configured", config.Provider);
                continue;
            }

            switch (config.Provider.ToLowerInvariant())
            {
                case "openai":
                    RegisterOpenAI(builder, config);
                    break;
                case "gemini":
                    RegisterGemini(builder, config);
                    break;
                case "claude":
                    RegisterClaude(builder, config);
                    break;
                default:
                    Log.Warning("Unknown cloud provider: {Provider}", config.Provider);
                    break;
            }
        }

        return builder;
    }

    private static void RegisterOpenAI(IKernelBuilder builder, LlmProviderConfig config)
    {
        Log.Information("Registering OpenAI provider: {ModelId}", config.ModelId);

#pragma warning disable SKEXP0010
        builder.AddOpenAIChatCompletion(
            modelId: config.ModelId,
            apiKey: config.ApiKey,
            serviceId: "cloud-openai"
        );
#pragma warning restore SKEXP0010
    }

    private static void RegisterGemini(IKernelBuilder builder, LlmProviderConfig config)
    {
        Log.Information("Registering Gemini provider: {ModelId}", config.ModelId);

        // Gemini uses OpenAI-compatible endpoint via Google AI Studio
#pragma warning disable SKEXP0010
        builder.AddOpenAIChatCompletion(
            modelId: config.ModelId,
            endpoint: new Uri("https://generativelanguage.googleapis.com/v1beta/openai/"),
            apiKey: config.ApiKey,
            serviceId: "cloud-gemini"
        );
#pragma warning restore SKEXP0010
    }

    private static void RegisterClaude(IKernelBuilder builder, LlmProviderConfig config)
    {
        Log.Information("Registering Claude provider: {ModelId}", config.ModelId);

        // Claude via Anthropic's OpenAI-compatible endpoint
#pragma warning disable SKEXP0010
        builder.AddOpenAIChatCompletion(
            modelId: config.ModelId,
            endpoint: new Uri("https://api.anthropic.com/v1/"),
            apiKey: config.ApiKey,
            serviceId: "cloud-claude"
        );
#pragma warning restore SKEXP0010
    }
}
