using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace RazorX.Infrastructure.Persistence.Seeding;

/// <summary>
/// Prepares the database at startup: applies migrations (or creates the schema) and optionally
/// seeds demo data, as configured by <see cref="DatabaseOptions"/>.
/// </summary>
/// <remarks>Invoked through <c>IServiceProvider.InitializeDatabaseAsync()</c> from <c>Program.cs</c>.</remarks>
/// <param name="db">DbContext to initialize.</param>
/// <param name="options">The "Database" configuration section.</param>
/// <param name="logger">Startup logging.</param>
public sealed class DatabaseInitializer(
    AppDbContext db,
    IOptions<DatabaseOptions> options,
    ILogger<DatabaseInitializer> logger)
{
    /// <summary>Runs schema initialization, then seeding, according to configuration.</summary>
    /// <param name="cancellationToken">Cancels initialization.</param>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var settings = options.Value;

        // ---- Schema -------------------------------------------------------------------------
        switch (settings.Initialization)
        {
            case DatabaseInitialization.Migrate:
                logger.LogInformation("Applying EF Core migrations");
                await db.Database.MigrateAsync(cancellationToken);
                break;
            case DatabaseInitialization.EnsureCreated:
                await db.Database.EnsureCreatedAsync(cancellationToken);
                break;
        }

        // ---- Demo data (only into an empty table, so it never duplicates) --------------------
        if (settings.SeedSampleData && !await db.Contacts.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Seeding sample contacts");
            db.Contacts.AddRange(SampleContacts.Create());
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
