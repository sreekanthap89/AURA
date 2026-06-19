namespace AURA.Core.Models;

/// <summary>
/// An indexed application entry from the system.
/// </summary>
public sealed class AppEntry
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public string? IconPath { get; set; }
    public string? Category { get; set; }
    public DateTime? LastLaunched { get; set; }
    public int LaunchCount { get; set; }
}

/// <summary>
/// An entity node in the knowledge graph.
/// </summary>
public sealed class KnowledgeNode
{
    public long Id { get; set; }
    public string Entity { get; set; } = "";
    public string EntityType { get; set; } = ""; // person, project, file, topic, preference
    public string? Content { get; set; }
    public string? EmbeddingId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// A relationship edge in the knowledge graph.
/// </summary>
public sealed class KnowledgeEdge
{
    public long Id { get; set; }
    public long SourceId { get; set; }
    public long TargetId { get; set; }
    public string Relationship { get; set; } = ""; // works_on, uses, prefers, etc.
    public double Weight { get; set; } = 1.0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// A cached auto-generated script.
/// </summary>
public sealed class ScriptEntry
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Language { get; set; } = "python";
    public string FilePath { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastUsed { get; set; } = DateTime.UtcNow;
    public int UseCount { get; set; } = 1;
    public string Tags { get; set; } = ""; // comma-separated
}

/// <summary>
/// Audit log entry for tool/plugin executions.
/// </summary>
public sealed class ToolExecution
{
    public long Id { get; set; }
    public string ToolName { get; set; } = "";
    public string? InputJson { get; set; }
    public string? OutputJson { get; set; }
    public long DurationMs { get; set; }
    public bool Success { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
