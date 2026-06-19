namespace AURA.Core.Database;

public static class DbInitializer
{
    public static void Initialize(AuraDbContext context)
    {
        // Creates the database schema and all tables
        context.Initialize();
        
        // Seed initial data if necessary.
        // E.g. default settings, base knowledge nodes.
    }
}
