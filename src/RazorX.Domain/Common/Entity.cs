namespace RazorX.Domain.Common;

/// <summary>
/// Base type for every entity (anything with an identity that persists over time).
/// </summary>
/// <remarks>
/// Ids are created here in the domain, not by the database. That means:
/// <list type="bullet">
///   <item>An entity has a valid <see cref="Id"/> the moment it is constructed, before it is ever saved.</item>
///   <item>Version 7 GUIDs are time-ordered, so they index well (no page-splitting like random v4 GUIDs).</item>
///   <item>The same code works on SQLite, SQL Server and PostgreSQL without identity/sequence config.</item>
/// </list>
/// </remarks>
public abstract class Entity
{
    /// <summary>Unique, time-ordered identifier assigned when the entity is created.</summary>
    public Guid Id { get; protected init; } = Guid.CreateVersion7();
}
