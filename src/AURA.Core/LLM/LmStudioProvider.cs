using AURA.Core.Models;
using Microsoft.SemanticKernel;
using Serilog;

namespace AURA.Core.LLM;

/// <summary>
/// Registers the local LM Studio server as an OpenAI-compatible chat completion provider.
/// </summary>
public static class LmStudioProvider
{
    /// <summary>
    /// Configures the Semantic Kernel builder with a local LM Studio connection.
    /// </summary>
    public static IKernelBuilder AddLmStudio(this IKernelBuilder builder, LlmProviderConfig config)
    {
        var endpoint = new Uri(config.Endpoint);
        var modelId = config.ModelId == "auto" ? "local-model" : config.ModelId;
        
        Log.Information("Registering LM Studio provider: {Endpoint}, Model: {ModelId}", endpoint, modelId);

#pragma warning disable SKEXP0010
        builder.AddOpenAIChatCompletion(
            modelId: modelId,
            endpoint: endpoint,
            apiKey: "lm-studio", // LM Studio doesn't require a real key
            serviceId: "lm-studio-local"
        );
#pragma warning restore SKEXP0010

        return builder;
    }

    /// <summary>
    /// Checks if LM Studio server is reachable.
    /// </summary>
    public static async Task<bool> IsAvailableAsync(string endpoint, int timeoutMs = 3000)
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromMilliseconds(timeoutMs) };
            var response = await client.GetAsync($"{endpoint.TrimEnd('/')}/models");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Log.Warning("LM Studio health check failed: {Error}", ex.Message);
            return false;
        }
    }

    /// <summary>
    /// Auto-detects the loaded model name from LM Studio.
    /// </summary>
    public static async Task<string?> DetectModelNameAsync(string endpoint)
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            var response = await client.GetAsync($"{endpoint.TrimEnd('/')}/models");
            if (!response.IsSuccessStatusCode) return null;

            var json = await response.Content.ReadAsStringAsync();
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            var data = doc.RootElement.GetProperty("data");
            if (data.GetArrayLength() > 0)
            {
                return data[0].GetProperty("id").GetString();
            }
        }
        catch (Exception ex)
        {
            Log.Warning("Failed to detect LM Studio model: {Error}", ex.Message);
        }

        return null;
    }
}
