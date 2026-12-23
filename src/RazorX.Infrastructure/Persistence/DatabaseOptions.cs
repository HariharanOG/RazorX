namespace RazorX.Infrastructure.Persistence;

/// <summary>
/// Settings bound from the <c>"Database"</c> section of appsettings.
/// </summary>
/// <example>
/// <code>
/// "Database": {
///   "Initialization": "Migrate",   // None | Migrate | EnsureCreated
///   "SeedSampleData": true
/// }
/// </code>
/// </example>
public sealed class DatabaseOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Database";

    /// <summary>What to do with the schema at startup. Defaults to <see cref="DatabaseInitialization.None"/> (safe for production).</summary>
    public DatabaseInitialization Initialization { get; set; } = DatabaseInitialization.None;

    /// <summary>Insert demo data when the database has no contacts. Defaults to false.</summary>
    public bool SeedSampleData { get; set; }
}
