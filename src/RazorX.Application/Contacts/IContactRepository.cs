using RazorX.Application.Common;
using RazorX.Domain.Contacts;

namespace RazorX.Application.Contacts;

/// <summary>
/// Persistence "port" for contacts: what the Application layer needs from storage, without saying how.
/// </summary>
/// <remarks>
/// Implemented by <c>ContactRepository</c> (EF Core) in Infrastructure, and by an in-memory fake in the
/// Application tests. <see cref="Add"/> and <see cref="Remove"/> only stage changes; call
/// <c>IUnitOfWork.SaveChangesAsync</c> to commit.
/// </remarks>
public interface IContactRepository
{
    /// <summary>Loads a contact for reading or modifying (changes are tracked until saved).</summary>
    /// <param name="id">Contact id.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The contact, or <c>null</c> if it doesn't exist.</returns>
    Task<Contact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Finds contacts whose name, email or company contains <paramref name="term"/> (case-insensitive).</summary>
    /// <param name="term">Search text; null/blank returns everyone.</param>
    /// <param name="page">1-based page number (already validated by the caller).</param>
    /// <param name="pageSize">Items per page (already clamped by the caller).</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>One page of results, favorites first, then by last and first name.</returns>
    Task<PagedResult<Contact>> SearchAsync(string? term, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Counts all contacts.</summary>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<int> CountAsync(CancellationToken cancellationToken = default);

    /// <summary>Checks whether another contact already uses an email address.</summary>
    /// <param name="normalizedEmail">Email already passed through <see cref="Contact.NormalizeEmail"/>.</param>
    /// <param name="excludeId">Contact to ignore (the one being edited), or <c>null</c> when creating.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<bool> EmailExistsAsync(string normalizedEmail, Guid? excludeId, CancellationToken cancellationToken = default);

    /// <summary>Stages a new contact for insertion.</summary>
    /// <param name="contact">The contact to add.</param>
    void Add(Contact contact);

    /// <summary>Stages a contact for deletion.</summary>
    /// <param name="contact">A contact previously loaded with <see cref="GetByIdAsync"/>.</param>
    void Remove(Contact contact);
}
