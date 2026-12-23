namespace RazorX.Infrastructure.Persistence;

/// <summary>
/// How the app prepares the database schema at startup. Set via <c>Database:Initialization</c>.
/// </summary>
public enum DatabaseInitialization
{
    /// <summary>
    /// Leave the schema alone. Use in production and apply migrations from your deployment pipeline
    /// (<c>dotnet ef database update</c> or a migration bundle).
    /// </summary>
    None,

    /// <summary>Apply pending EF Core migrations at startup. The default for Development.</summary>
    Migrate,

    /// <summary>
    /// Create the schema directly from the model, ignoring migrations. Used by the integration tests,
    /// which run on in-memory SQLite whatever provider the app uses.
    /// </summary>
    EnsureCreated,
}
