using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RazorX.Infrastructure.Persistence;
using RazorX.Infrastructure.Persistence.Interceptors;

namespace RazorX.Web.Tests.Infrastructure;

/// <summary>
/// Boots the real app (Program.cs: middleware, endpoints, components) in memory for integration tests,
/// swapping the database for an in-memory SQLite connection that lives as long as the factory.
/// </summary>
/// <remarks>
/// <para>
/// Works whichever provider the app was generated with (SQLite, SQL Server, PostgreSQL): the app's own
/// DbContext registration is removed and replaced, and the schema is built with EnsureCreated (not
/// migrations, which are provider-specific). The sample data is seeded so tests have something to query.
/// </para>
/// <para>
/// Use as an xUnit class fixture (<c>IClassFixture&lt;TestWebAppFactory&gt;</c>): one app + database per
/// test class. Tests in a class share data, so give created records unique values.
/// </para>
/// </remarks>
public sealed class TestWebAppFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// An in-memory SQLite database exists only while a connection is open, so the factory keeps this
    /// one open for its whole lifetime and every DbContext shares it.
    /// </summary>
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    /// <summary>Overrides configuration and services before the app starts.</summary>
    /// <param name="builder">The test host builder.</param>
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();

        // ---- Configuration (overrides appsettings) ------------------------------------------
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Data Source=:memory:"); // satisfies AddInfrastructure's check
        builder.UseSetting("Database:Initialization", nameof(DatabaseInitialization.EnsureCreated));
        builder.UseSetting("Database:SeedSampleData", "true");

        // ---- Services (run after the app's own registrations) ---------------------------------
        builder.ConfigureTestServices(services =>
        {
            // Remove the app's provider configuration. EF Core 9+ stores it in
            // IDbContextOptionsConfiguration<T>, so both registrations must go.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();

            services.AddDbContext<AppDbContext>((sp, options) => options
                .UseSqlite(_connection)
                .AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>()));
        });
    }

    /// <summary>Shuts the app down, then closes the connection (which discards the in-memory database).</summary>
    /// <param name="disposing">True when called from Dispose().</param>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
