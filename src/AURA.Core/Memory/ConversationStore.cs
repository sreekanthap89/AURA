using AURA.Core.Models;
using Microsoft.Data.Sqlite;
using Serilog;

namespace AURA.Core.Memory;

/// <summary>
/// Manages conversation persistence in SQLite.
/// Supports full CRUD, history loading, and keyword search.
/// </summary>
public sealed class ConversationStore
{
    private readonly Database.AuraDbContext _db;

    public ConversationStore(Database.AuraDbContext db)
    {
        _db = db;
    }

    public Conversation CreateConversation(string title = "New Conversation")
    {
        var conn = _db.GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Conversations (Title) VALUES (@title) RETURNING Id, CreatedAt";
        cmd.Parameters.AddWithValue("@title", title);

        using var reader = cmd.ExecuteReader();
        reader.Read();
        return new Conversation
        {
            Id = reader.GetInt64(0),
            Title = title,
            CreatedAt = DateTime.Parse(reader.GetString(1)),
        };
    }

    public void AddMessage(long conversationId, string role, string content, string? toolCallsJson = null)
    {
        var conn = _db.GetConnection();
        using var transaction = conn.BeginTransaction();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Messages (ConversationId, Role, Content, ToolCallsJson)
            VALUES (@convId, @role, @content, @toolCalls);
            """;
        cmd.Parameters.AddWithValue("@convId", conversationId);
        cmd.Parameters.AddWithValue("@role", role);
        cmd.Parameters.AddWithValue("@content", content);
        cmd.Parameters.AddWithValue("@toolCalls", (object?)toolCallsJson ?? DBNull.Value);
        cmd.ExecuteNonQuery();

        using var updateCmd = conn.CreateCommand();
        updateCmd.CommandText = """
            UPDATE Conversations 
            SET UpdatedAt = datetime('now'), 
                MessageCount = (SELECT COUNT(*) FROM Messages WHERE ConversationId = @convId)
            WHERE Id = @convId;
            """;
        updateCmd.Parameters.AddWithValue("@convId", conversationId);
        updateCmd.ExecuteNonQuery();

        transaction.Commit();
    }

    public List<ChatMessage> GetMessages(long conversationId, int limit = 50)
    {
        var conn = _db.GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, ConversationId, Role, Content, Timestamp, TokenCount, ToolCallsJson
            FROM Messages 
            WHERE ConversationId = @convId
            ORDER BY Timestamp DESC
            LIMIT @limit
            """;
        cmd.Parameters.AddWithValue("@convId", conversationId);
        cmd.Parameters.AddWithValue("@limit", limit);

        var messages = new List<ChatMessage>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            messages.Add(new ChatMessage
            {
                Id = reader.GetInt64(0),
                ConversationId = reader.GetInt64(1),
                Role = reader.GetString(2),
                Content = reader.GetString(3),
                Timestamp = DateTime.Parse(reader.GetString(4)),
                TokenCount = reader.GetInt32(5),
                ToolCallsJson = reader.IsDBNull(6) ? null : reader.GetString(6),
            });
        }

        messages.Reverse(); // chronological order
        return messages;
    }

    public Conversation? GetLastActiveConversation()
    {
        var conn = _db.GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, Title, CreatedAt, UpdatedAt, MessageCount, Summary
            FROM Conversations
            ORDER BY UpdatedAt DESC
            LIMIT 1
            """;

        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;

        return new Conversation
        {
            Id = reader.GetInt64(0),
            Title = reader.GetString(1),
            CreatedAt = DateTime.Parse(reader.GetString(2)),
            UpdatedAt = DateTime.Parse(reader.GetString(3)),
            MessageCount = reader.GetInt32(4),
            Summary = reader.IsDBNull(5) ? null : reader.GetString(5),
        };
    }

    public List<Conversation> GetAllConversations(int limit = 50)
    {
        var conn = _db.GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, Title, CreatedAt, UpdatedAt, MessageCount, Summary
            FROM Conversations
            ORDER BY UpdatedAt DESC
            LIMIT @limit
            """;
        cmd.Parameters.AddWithValue("@limit", limit);

        var conversations = new List<Conversation>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            conversations.Add(new Conversation
            {
                Id = reader.GetInt64(0),
                Title = reader.GetString(1),
                CreatedAt = DateTime.Parse(reader.GetString(2)),
                UpdatedAt = DateTime.Parse(reader.GetString(3)),
                MessageCount = reader.GetInt32(4),
                Summary = reader.IsDBNull(5) ? null : reader.GetString(5),
            });
        }

        return conversations;
    }

    public void UpdateConversationSummary(long conversationId, string summary)
    {
        var conn = _db.GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Conversations SET Summary = @summary WHERE Id = @id";
        cmd.Parameters.AddWithValue("@summary", summary);
        cmd.Parameters.AddWithValue("@id", conversationId);
        cmd.ExecuteNonQuery();
    }

    public List<ChatMessage> SearchMessages(string keyword, int limit = 20)
    {
        var conn = _db.GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, ConversationId, Role, Content, Timestamp, TokenCount, ToolCallsJson
            FROM Messages
            WHERE Content LIKE @keyword
            ORDER BY Timestamp DESC
            LIMIT @limit
            """;
        cmd.Parameters.AddWithValue("@keyword", $"%{keyword}%");
        cmd.Parameters.AddWithValue("@limit", limit);

        var messages = new List<ChatMessage>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            messages.Add(new ChatMessage
            {
                Id = reader.GetInt64(0),
                ConversationId = reader.GetInt64(1),
                Role = reader.GetString(2),
                Content = reader.GetString(3),
                Timestamp = DateTime.Parse(reader.GetString(4)),
                TokenCount = reader.GetInt32(5),
                ToolCallsJson = reader.IsDBNull(6) ? null : reader.GetString(6),
            });
        }

        return messages;
    }
}
