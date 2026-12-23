using RazorX.Application.Common;

namespace RazorX.Application.Contacts;

/// <summary>
/// Everything the UI can do with contacts. Pages and htmx endpoints in the Web layer depend on this
/// interface, never on repositories or the DbContext directly.
/// </summary>
/// <remarks>
/// Queries return DTOs. Commands return a <see cref="Result{T}"/> so the caller can tell success,
/// validation failure and "not found" apart without exceptions.
/// </remarks>
public interface IContactService
{
    /// <summary>Searches contacts and returns one page.</summary>
    /// <param name="term">Search text (name, email or company); null/blank lists everyone.</param>
    /// <param name="page">1-based page number; values below 1 are treated as 1.</param>
    /// <param name="pageSize">Items per page; clamped to 1..<see cref="ContactService.MaxPageSize"/>.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<PagedResult<ContactDto>> SearchAsync(string? term, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Gets a single contact.</summary>
    /// <param name="id">Contact id.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The contact, or <c>null</c> if it doesn't exist.</returns>
    Task<ContactDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Counts all contacts.</summary>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<int> CountAsync(CancellationToken cancellationToken = default);

    /// <summary>Validates the input and creates a contact.</summary>
    /// <param name="input">Submitted form values.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns><c>Ok</c> with the new contact, or <c>Invalid</c> with field errors.</returns>
    Task<Result<ContactDto>> CreateAsync(ContactInput input, CancellationToken cancellationToken = default);

    /// <summary>Validates the input and replaces a contact's details.</summary>
    /// <param name="id">Contact to update.</param>
    /// <param name="input">Submitted form values (all fields; blanks clear optional values).</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns><c>Ok</c> with the updated contact, <c>Invalid</c> with field errors, or <c>NotFound</c>.</returns>
    Task<Result<ContactDto>> UpdateAsync(Guid id, ContactInput input, CancellationToken cancellationToken = default);

    /// <summary>Stars or un-stars a contact.</summary>
    /// <param name="id">Contact id.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns><c>Ok</c> with the updated contact, or <c>NotFound</c>.</returns>
    Task<Result<ContactDto>> ToggleFavoriteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Deletes a contact.</summary>
    /// <param name="id">Contact id.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns><c>Ok</c> with the deleted contact's last state (handy for "X was deleted" messages), or <c>NotFound</c>.</returns>
    Task<Result<ContactDto>> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Validates a single email value (format and uniqueness). Used for inline validation while typing.</summary>
    /// <param name="email">Email as typed.</param>
    /// <param name="excludeId">Contact being edited (its own email isn't a duplicate), or <c>null</c> when creating.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>An error message, or <c>null</c> if the email is acceptable.</returns>
    Task<string?> ValidateEmailAsync(string? email, Guid? excludeId, CancellationToken cancellationToken = default);
}
