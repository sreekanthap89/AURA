namespace AURA.Core.Models;

/// <summary>
/// Root configuration for A.U.R.A.
/// </summary>
public sealed class AuraSettings
{
    public LlmSettings Llm { get; set; } = new();
    public string Hotkey { get; set; } = "Ctrl+Space";
    public DatabaseSettings Database { get; set; } = new();
    public ScriptSettings Scripts { get; set; } = new();
    public WebSearchSettings WebSearch { get; set; } = new();
    public AvatarSettings Avatar { get; set; } = new();
    public LoggingSettings Logging { get; set; } = new();
}

public sealed class LlmSettings
{
    public LlmProviderConfig Primary { get; set; } = new();
    public List<LlmProviderConfig> Fallback { get; set; } = [];
    public string EscalationPolicy { get; set; } = "auto"; // auto, always-local, always-cloud
    public int MaxAutoFunctionCalls { get; set; } = 10;
}

public sealed class LlmProviderConfig
{
    public string Provider { get; set; } = "LmStudio"; // LmStudio, OpenAI, Gemini, Claude
    public string Endpoint { get; set; } = "http://localhost:1234/v1";
    public string ModelId { get; set; } = "auto";
    public string ApiKey { get; set; } = "";
    public int TimeoutSeconds { get; set; } = 120;
}

public sealed class DatabaseSettings
{
    public string Path { get; set; } = "aura_data/aura.db";
}

public sealed class ScriptSettings
{
    public string CachePath { get; set; } = "aura_data/scripts";
    public string PythonPath { get; set; } = "python";
    public int TimeoutSeconds { get; set; } = 60;
}

public sealed class WebSearchSettings
{
    public string Provider { get; set; } = "Bing";
    public string ApiKey { get; set; } = "";
}

public sealed class AvatarSettings
{
    public int ParticleCount { get; set; } = 800;
    public string PrimaryColor { get; set; } = "#00E5FF";
    public string SecondaryColor { get; set; } = "#0088FF";
}

public sealed class LoggingSettings
{
    public string Path { get; set; } = "aura_data/logs/aura-.log";
    public string MinLevel { get; set; } = "Information";
}
