using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RazorX.Application.Abstractions;
using RazorX.Application.Contacts;
using RazorX.Infrastructure.Persistence;
using RazorX.Infrastructure.Persistence.Interceptors;
using RazorX.Infrastructure.Persistence.Repositories;
using RazorX.Infrastructure.Persistence.Seeding;

namespace RazorX.Infrastructure;

/// <summary>
/// Registers the Infrastructure layer (EF Core, repositories, database tooling) with the DI container.
/// </summary>
public static class DependencyInjection
{
    /// <summary>Name of the connection string in <c>appsettings.json</c> → <c>ConnectionStrings</c>.</summary>
    public const string ConnectionStringName = "DefaultConnection";

    /// <summary>
    /// Adds EF Core, the unit of work, repositories and the database initializer.
    /// Called once from the Web composition root.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="configuration">App configuration (connection string and the "Database" section).</param>
    /// <returns>The same <paramref name="services"/> instance, for chaining.</returns>
    /// <exception cref="InvalidOperationException">The connection string is missing.</exception>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");

        // ---- Settings and shared services -----------------------------------------------------
        services.AddOptions<DatabaseOptions>().Bind(configuration.GetSection(DatabaseOptions.SectionName));
        services.TryAddSingleton(TimeProvider.System); // swap for a fake TimeProvider in tests
        services.AddSingleton<AuditableEntityInterceptor>();

        // ---- EF Core --------------------------------------------------------------------------
        // Provider selection below uses template conditionals (resolved by dotnet new); the template
        // source compiles the SQLite branch. Don't write the directive keyword in comments in this file:
        // the template engine treats it as a real conditional.
        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
#if (UseSqlServer)
            options.UseSqlServer(connectionString);
#elif (UsePostgres)
            options.UseNpgsql(connectionString);
#else
            options.UseSqlite(connectionString);
#endif
            options.AddInterceptors(serviceProvider.GetRequiredService<AuditableEntityInterceptor>());
        });

        // ---- Application ports ----------------------------------------------------------------
        // IUnitOfWork resolves to the *same* scoped AppDbContext the repositories use, so one
        // SaveChanges commits everything staged during the request.
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IContactRepository, ContactRepository>();

        // ---- Tooling --------------------------------------------------------------------------
        services.AddScoped<DatabaseInitializer>();

        return services;
    }

    /// <summary>
    /// Migrates / creates / seeds the database according to the "Database" configuration section.
    /// Call once at startup, after <c>builder.Build()</c>.
    /// </summary>
    /// <param name="services">The app's root service provider.</param>
    /// <param name="cancellationToken">Cancels initialization.</param>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        // The DbContext is scoped, so resolve it inside a scope rather than from the root provider.
        await using var scope = services.CreateAsyncScope();
        var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
        await initializer.InitializeAsync(cancellationToken);
    }
}
