using AURA.Core.Database;
using AURA.Core.Models;
using Microsoft.Data.Sqlite;
using Serilog;

namespace AURA.Core.Services;

/// <summary>
/// Saves and manages generated scripts.
/// </summary>
public sealed class ScriptCacheService
{
    private readonly AuraDbContext _dbContext;

    public ScriptCacheService(AuraDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task SaveScriptAsync(ScriptEntry script)
    {
        using var conn = _dbContext.GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO ScriptCache (Name, Description, Language, FilePath, Tags)
            VALUES (@name, @desc, @lang, @path, @tags)
            """;
        cmd.Parameters.AddWithValue("@name", script.Name);
        cmd.Parameters.AddWithValue("@desc", script.Description);
        cmd.Parameters.AddWithValue("@lang", script.Language);
        cmd.Parameters.AddWithValue("@path", script.FilePath);
        cmd.Parameters.AddWithValue("@tags", script.Tags);

        await cmd.ExecuteNonQueryAsync();
        Log.Information("Saved script to cache: {Name}", script.Name);
    }

    public async Task<List<ScriptEntry>> SearchScriptsAsync(string keyword)
    {
        var scripts = new List<ScriptEntry>();
        using var conn = _dbContext.GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, Name, Description, Language, FilePath, CreatedAt, LastUsed, UseCount, Tags
            FROM ScriptCache
            WHERE Name LIKE @keyword OR Description LIKE @keyword OR Tags LIKE @keyword
            """;
        cmd.Parameters.AddWithValue("@keyword", $"%{keyword}%");

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            scripts.Add(new ScriptEntry
            {
                Id = reader.GetInt64(0),
                Name = reader.GetString(1),
                Description = reader.GetString(2),
                Language = reader.GetString(3),
                FilePath = reader.GetString(4),
                CreatedAt = DateTime.Parse(reader.GetString(5)),
                LastUsed = DateTime.Parse(reader.GetString(6)),
                UseCount = reader.GetInt32(7),
                Tags = reader.GetString(8)
            });
        }

        return scripts;
    }

    public async Task MarkUsedAsync(long id)
    {
        using var conn = _dbContext.GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE ScriptCache 
            SET LastUsed = datetime('now'), UseCount = UseCount + 1
            WHERE Id = @id
            """;
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }
}
