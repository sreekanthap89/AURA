using Microsoft.Data.Sqlite;
using Serilog;

namespace AURA.Core.Database;

/// <summary>
/// Manages the SQLite database connection and schema for A.U.R.A.
/// Uses WAL mode for high-performance concurrent read/write.
/// </summary>
public sealed class AuraDbContext : IDisposable
{
    private readonly string _connectionString;
    private SqliteConnection? _connection;

    public AuraDbContext(string dbPath)
    {
        var dir = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        _connectionString = $"Data Source={dbPath};Cache=Shared";
    }

    public SqliteConnection GetConnection()
    {
        if (_connection is { State: System.Data.ConnectionState.Open })
            return _connection;

        _connection = new SqliteConnection(_connectionString);
        _connection.Open();

        // Performance tuning
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            PRAGMA journal_mode = WAL;
            PRAGMA synchronous = NORMAL;
            PRAGMA temp_store = MEMORY;
            PRAGMA cache_size = -8000;
            PRAGMA mmap_size = 268435456;
            PRAGMA foreign_keys = ON;
            """;
        cmd.ExecuteNonQuery();

        return _connection;
    }

    public void Initialize()
    {
        var conn = GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            -- Conversations
            CREATE TABLE IF NOT EXISTS Conversations (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                Title       TEXT NOT NULL DEFAULT 'New Conversation',
                CreatedAt   TEXT NOT NULL DEFAULT (datetime('now')),
                UpdatedAt   TEXT NOT NULL DEFAULT (datetime('now')),
                MessageCount INTEGER NOT NULL DEFAULT 0,
                Summary     TEXT
            );

            -- Messages
            CREATE TABLE IF NOT EXISTS Messages (
                Id              INTEGER PRIMARY KEY AUTOINCREMENT,
                ConversationId  INTEGER NOT NULL,
                Role            TEXT NOT NULL DEFAULT 'user',
                Content         TEXT NOT NULL DEFAULT '',
                Timestamp       TEXT NOT NULL DEFAULT (datetime('now')),
                TokenCount      INTEGER NOT NULL DEFAULT 0,
                ToolCallsJson   TEXT,
                FOREIGN KEY (ConversationId) REFERENCES Conversations(Id) ON DELETE CASCADE
            );

            CREATE INDEX IF NOT EXISTS IX_Messages_ConvId_Timestamp
                ON Messages(ConversationId, Timestamp);

            -- App Index
            CREATE TABLE IF NOT EXISTS AppIndex (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                Name        TEXT NOT NULL,
                Path        TEXT NOT NULL UNIQUE,
                IconPath    TEXT,
                Category    TEXT,
                LastLaunched TEXT,
                LaunchCount INTEGER NOT NULL DEFAULT 0
            );

            CREATE INDEX IF NOT EXISTS IX_AppIndex_Name ON AppIndex(Name);

            -- Settings (key-value)
            CREATE TABLE IF NOT EXISTS Settings (
                Key       TEXT PRIMARY KEY,
                Value     TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL DEFAULT (datetime('now'))
            );

            -- Tool Executions (audit log)
            CREATE TABLE IF NOT EXISTS ToolExecutions (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                ToolName    TEXT NOT NULL,
                InputJson   TEXT,
                OutputJson  TEXT,
                DurationMs  INTEGER NOT NULL DEFAULT 0,
                Success     INTEGER NOT NULL DEFAULT 1,
                Timestamp   TEXT NOT NULL DEFAULT (datetime('now'))
            );

            CREATE INDEX IF NOT EXISTS IX_ToolExec_Timestamp ON ToolExecutions(Timestamp);

            -- Script Cache
            CREATE TABLE IF NOT EXISTS ScriptCache (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                Name        TEXT NOT NULL,
                Description TEXT NOT NULL DEFAULT '',
                Language    TEXT NOT NULL DEFAULT 'python',
                FilePath    TEXT NOT NULL,
                CreatedAt   TEXT NOT NULL DEFAULT (datetime('now')),
                LastUsed    TEXT NOT NULL DEFAULT (datetime('now')),
                UseCount    INTEGER NOT NULL DEFAULT 1,
                Tags        TEXT NOT NULL DEFAULT ''
            );

            -- Knowledge Graph Nodes
            CREATE TABLE IF NOT EXISTS KnowledgeNodes (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                Entity      TEXT NOT NULL,
                EntityType  TEXT NOT NULL,
                Content     TEXT,
                EmbeddingId TEXT,
                CreatedAt   TEXT NOT NULL DEFAULT (datetime('now'))
            );

            CREATE INDEX IF NOT EXISTS IX_KnowledgeNodes_Entity ON KnowledgeNodes(Entity);
            CREATE INDEX IF NOT EXISTS IX_KnowledgeNodes_Type ON KnowledgeNodes(EntityType);

            -- Knowledge Graph Edges
            CREATE TABLE IF NOT EXISTS KnowledgeEdges (
                Id           INTEGER PRIMARY KEY AUTOINCREMENT,
                SourceId     INTEGER NOT NULL,
                TargetId     INTEGER NOT NULL,
                Relationship TEXT NOT NULL,
                Weight       REAL NOT NULL DEFAULT 1.0,
                CreatedAt    TEXT NOT NULL DEFAULT (datetime('now')),
                FOREIGN KEY (SourceId) REFERENCES KnowledgeNodes(Id) ON DELETE CASCADE,
                FOREIGN KEY (TargetId) REFERENCES KnowledgeNodes(Id) ON DELETE CASCADE
            );

            CREATE INDEX IF NOT EXISTS IX_KnowledgeEdges_Source ON KnowledgeEdges(SourceId);
            CREATE INDEX IF NOT EXISTS IX_KnowledgeEdges_Target ON KnowledgeEdges(TargetId);
            """;

        cmd.ExecuteNonQuery();
        Log.Information("AURA database initialized at {ConnectionString}", _connectionString);
    }

    public void Dispose()
    {
        _connection?.Dispose();
    }
}
