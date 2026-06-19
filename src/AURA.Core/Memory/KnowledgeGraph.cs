using AURA.Core.Database;
using Microsoft.Data.Sqlite;
using Serilog;

namespace AURA.Core.Memory;

/// <summary>
/// Lightweight in-process knowledge graph stored in SQLite.
/// </summary>
public sealed class KnowledgeGraph
{
    private readonly AuraDbContext _dbContext;

    public KnowledgeGraph(AuraDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<long> AddNodeAsync(string entity, string entityType, string? content = null)
    {
        using var conn = _dbContext.GetConnection();
        using var cmd = conn.CreateCommand();
        
        // Check if node already exists
        cmd.CommandText = "SELECT Id FROM KnowledgeNodes WHERE Entity = @entity COLLATE NOCASE";
        cmd.Parameters.AddWithValue("@entity", entity);
        var existingId = await cmd.ExecuteScalarAsync();
        if (existingId != null) return (long)existingId;

        using var insertCmd = conn.CreateCommand();
        insertCmd.CommandText = """
            INSERT INTO KnowledgeNodes (Entity, EntityType, Content)
            VALUES (@entity, @type, @content);
            SELECT last_insert_rowid();
            """;
        insertCmd.Parameters.AddWithValue("@entity", entity);
        insertCmd.Parameters.AddWithValue("@type", entityType);
        insertCmd.Parameters.AddWithValue("@content", content ?? (object)DBNull.Value);
        
        var id = (long)(await insertCmd.ExecuteScalarAsync())!;
        Log.Debug("Added KnowledgeNode: {Entity} ({Type})", entity, entityType);
        return id;
    }

    public async Task AddEdgeAsync(long sourceId, long targetId, string relationship, double weight = 1.0)
    {
        using var conn = _dbContext.GetConnection();
        using var cmd = conn.CreateCommand();
        
        cmd.CommandText = """
            INSERT INTO KnowledgeEdges (SourceId, TargetId, Relationship, Weight)
            VALUES (@source, @target, @rel, @weight);
            """;
        cmd.Parameters.AddWithValue("@source", sourceId);
        cmd.Parameters.AddWithValue("@target", targetId);
        cmd.Parameters.AddWithValue("@rel", relationship);
        cmd.Parameters.AddWithValue("@weight", weight);
        
        await cmd.ExecuteNonQueryAsync();
        Log.Debug("Added KnowledgeEdge: {Source} -[{Rel}]-> {Target}", sourceId, relationship, targetId);
    }
}
