namespace AURA.Core.Models;

/// <summary>
/// Represents a single message in a conversation.
/// </summary>
public sealed class ChatMessage
{
    public long Id { get; set; }
    public long ConversationId { get; set; }
    public string Role { get; set; } = "user"; // user, assistant, system, tool
    public string Content { get; set; } = "";
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public int TokenCount { get; set; }
    public string? ToolCallsJson { get; set; }
}

/// <summary>
/// Represents a conversation session.
/// </summary>
public sealed class Conversation
{
    public long Id { get; set; }
    public string Title { get; set; } = "New Conversation";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public int MessageCount { get; set; }
    public string? Summary { get; set; }
    public List<ChatMessage> Messages { get; set; } = [];
}
