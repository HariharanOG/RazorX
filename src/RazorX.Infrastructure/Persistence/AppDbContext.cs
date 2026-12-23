using Microsoft.EntityFrameworkCore;
using RazorX.Application.Abstractions;
using RazorX.Domain.Contacts;

namespace RazorX.Infrastructure.Persistence;

/// <summary>
/// The EF Core database session for the app. Also serves as the <see cref="IUnitOfWork"/>.
/// </summary>
/// <remarks>
/// Keep this class thin: one <see cref="DbSet{TEntity}"/> per aggregate and nothing else.
/// Table/column mapping lives in <c>Configurations/</c> (one <see cref="IEntityTypeConfiguration{TEntity}"/>
/// per entity), and cross-cutting behaviour lives in interceptors.
/// </remarks>
/// <param name="options">Provider, connection string and interceptors, configured in <c>DependencyInjection</c>.</param>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    /// <summary>The Contacts table.</summary>
    public DbSet<Contact> Contacts => Set<Contact>();

    /// <summary>Builds the model by applying every entity configuration in this assembly.</summary>
    /// <param name="modelBuilder">EF Core's model builder.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Picks up every IEntityTypeConfiguration<T> in this assembly (see Configurations/), so adding
        // an entity never requires editing this method.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
