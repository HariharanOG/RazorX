using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RazorX.Domain.Common;

namespace RazorX.Infrastructure.Persistence.Interceptors;

/// <summary>
/// EF Core interceptor that stamps <see cref="AuditableEntity.CreatedAtUtc"/> and
/// <see cref="AuditableEntity.UpdatedAtUtc"/> just before changes are saved.
/// </summary>
/// <remarks>
/// Registered as a singleton and attached to the DbContext in <c>DependencyInjection</c>. Uses
/// <see cref="TimeProvider"/> instead of <c>DateTime.UtcNow</c> so tests can control the clock.
/// </remarks>
/// <param name="timeProvider">Source of the current time.</param>
public sealed class AuditableEntityInterceptor(TimeProvider timeProvider) : SaveChangesInterceptor
{
    /// <summary>Runs before a synchronous <c>SaveChanges()</c>.</summary>
    /// <param name="eventData">Holds the DbContext being saved.</param>
    /// <param name="result">Passed through unchanged.</param>
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Stamp(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    /// <summary>Runs before <c>SaveChangesAsync()</c>, the path the app normally uses.</summary>
    /// <param name="eventData">Holds the DbContext being saved.</param>
    /// <param name="result">Passed through unchanged.</param>
    /// <param name="cancellationToken">Cancels the save.</param>
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Stamp(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    /// <summary>Sets timestamps on every added or modified auditable entity the context is tracking.</summary>
    /// <param name="context">The DbContext being saved (null only in unusual EF code paths).</param>
    private void Stamp(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        foreach (var entry in context.ChangeTracker.Entries<AuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.MarkCreated(utcNow);
                    break;
                case EntityState.Modified:
                    entry.Entity.MarkUpdated(utcNow);
                    break;
            }
        }
    }
}
