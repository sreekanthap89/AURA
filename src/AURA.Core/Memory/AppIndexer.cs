using AURA.Core.Database;
using AURA.Core.Models;
using Microsoft.Data.Sqlite;
using Serilog;

namespace AURA.Core.Memory;

/// <summary>
/// Scans the system for installed applications and stores them in the AppIndex table.
/// </summary>
public sealed class AppIndexer
{
    private readonly AuraDbContext _dbContext;

    public AppIndexer(AuraDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task IndexAppsAsync()
    {
        Log.Information("Starting background app indexing...");
        
        try
        {
            var apps = await Task.Run(() => GetInstalledApps());
            
            using var conn = _dbContext.GetConnection();
            using var transaction = conn.BeginTransaction();
            
            // clear existing index if doing full refresh
            using var clearCmd = conn.CreateCommand();
            clearCmd.CommandText = "DELETE FROM AppIndex";
            clearCmd.ExecuteNonQuery();

            using var insertCmd = conn.CreateCommand();
            insertCmd.CommandText = """
                INSERT INTO AppIndex (Name, Path, Category)
                VALUES (@name, @path, @category)
                """;
                
            var nameParam = insertCmd.Parameters.Add("@name", SqliteType.Text);
            var pathParam = insertCmd.Parameters.Add("@path", SqliteType.Text);
            var categoryParam = insertCmd.Parameters.Add("@category", SqliteType.Text);

            foreach (var app in apps)
            {
                nameParam.Value = app.Name;
                pathParam.Value = app.Path;
                categoryParam.Value = app.Category ?? (object)DBNull.Value;
                
                try 
                {
                    insertCmd.ExecuteNonQuery();
                }
                catch (SqliteException) 
                {
                    // Ignore unique constraint violations for duplicate paths
                }
            }

            transaction.Commit();
            Log.Information("App indexing complete. Found {Count} apps.", apps.Count);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to index apps.");
        }
    }

    private List<AppEntry> GetInstalledApps()
    {
        var apps = new List<AppEntry>();
        
        // Scan Start Menu shortcuts
        var startMenuPath = Environment.GetFolderPath(Environment.SpecialFolder.StartMenu);
        var commonStartMenuPath = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu);
        
        ScanDirectory(startMenuPath, apps);
        ScanDirectory(commonStartMenuPath, apps);
        
        return apps;
    }

    private void ScanDirectory(string dir, List<AppEntry> apps)
    {
        if (!Directory.Exists(dir)) return;

        try
        {
            foreach (var file in Directory.GetFiles(dir, "*.lnk", SearchOption.AllDirectories))
            {
                var name = Path.GetFileNameWithoutExtension(file);
                apps.Add(new AppEntry { Name = name, Path = file, Category = "Shortcut" });
            }
        }
        catch (UnauthorizedAccessException) { }
    }
}
