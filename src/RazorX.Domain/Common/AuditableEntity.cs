namespace RazorX.Domain.Common;

/// <summary>
/// An <see cref="Entity"/> that records when it was created and last changed.
/// </summary>
/// <remarks>
/// You never set these yourself. <c>AuditableEntityInterceptor</c> in Infrastructure stamps them
/// automatically every time <c>SaveChanges</c> runs, so application code can't forget to.
/// Inherit from this instead of <see cref="Entity"/> for any entity that should be audited.
/// </remarks>
public abstract class AuditableEntity : Entity
{
    /// <summary>When the entity was first saved (UTC).</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>When the entity was last modified (UTC), or <c>null</c> if it never has been.</summary>
    public DateTime? UpdatedAtUtc { get; private set; }

    /// <summary>Records the creation time. Called by the persistence layer when the entity is inserted.</summary>
    /// <param name="utcNow">The current UTC time.</param>
    public void MarkCreated(DateTime utcNow) => CreatedAtUtc = utcNow;

    /// <summary>Records the modification time. Called by the persistence layer when the entity is updated.</summary>
    /// <param name="utcNow">The current UTC time.</param>
    public void MarkUpdated(DateTime utcNow) => UpdatedAtUtc = utcNow;
}
