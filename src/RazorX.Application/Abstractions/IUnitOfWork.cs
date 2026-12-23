namespace RazorX.Application.Abstractions;

/// <summary>
/// Commits every change made through repositories during the current request, atomically.
/// </summary>
/// <remarks>
/// Repositories only <em>stage</em> changes (<c>Add</c>, <c>Remove</c>, mutating tracked entities).
/// Nothing hits the database until a use case calls <see cref="SaveChangesAsync"/>, so a use case that
/// touches several aggregates either saves all of them or none.
/// Implemented by <c>AppDbContext</c> in Infrastructure.
/// </remarks>
public interface IUnitOfWork
{
    /// <summary>Persists all staged changes in a single transaction.</summary>
    /// <param name="cancellationToken">Cancels the save (e.g. when the HTTP request is aborted).</param>
    /// <returns>The number of rows written.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
