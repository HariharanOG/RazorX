using RazorX.Application.Abstractions;
using RazorX.Application.Common;
using RazorX.Domain.Contacts;

namespace RazorX.Application.Contacts;

/// <summary>
/// Contact use cases. Each command method follows the same recipe:
/// <list type="number">
///   <item>Load what's needed through the repository (return <c>NotFound</c> if missing).</item>
///   <item>Validate the input (return <c>Invalid</c> with field errors).</item>
///   <item>Ask the domain entity to change itself.</item>
///   <item>Commit with <see cref="IUnitOfWork.SaveChangesAsync"/> and return a DTO.</item>
/// </list>
/// </summary>
/// <param name="contacts">Persistence port for contacts.</param>
/// <param name="unitOfWork">Commits staged changes.</param>
public sealed class ContactService(IContactRepository contacts, IUnitOfWork unitOfWork) : IContactService
{
    /// <summary>Upper bound for <c>pageSize</c> so a client can't request the whole table at once.</summary>
    public const int MaxPageSize = 100;

    /// <summary>Message shown when an email is already taken (also used by tests).</summary>
    public const string DuplicateEmailMessage = "Another contact already uses this email address.";

    // ---- Queries -----------------------------------------------------------------------------

    /// <inheritdoc />
    public async Task<PagedResult<ContactDto>> SearchAsync(string? term, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var result = await contacts.SearchAsync(
            term,
            Math.Max(page, 1),
            Math.Clamp(pageSize, 1, MaxPageSize),
            cancellationToken);

        return result.Map(c => c.ToDto());
    }

    /// <inheritdoc />
    public async Task<ContactDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var contact = await contacts.GetByIdAsync(id, cancellationToken);
        return contact?.ToDto();
    }

    /// <inheritdoc />
    public Task<int> CountAsync(CancellationToken cancellationToken = default) => contacts.CountAsync(cancellationToken);

    // ---- Commands ----------------------------------------------------------------------------

    /// <inheritdoc />
    public async Task<Result<ContactDto>> CreateAsync(ContactInput input, CancellationToken cancellationToken = default)
    {
        var errors = await ValidateAsync(input, excludeId: null, cancellationToken);
        if (!errors.IsValid)
        {
            return Result<ContactDto>.Invalid(errors.ToDictionary());
        }

        // Validation passed, so the non-null assertions (!) below are safe.
        var contact = Contact.Create(input.FirstName!, input.LastName!, input.Email!, input.Phone, input.Company, input.Notes);
        contacts.Add(contact);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<ContactDto>.Success(contact.ToDto());
    }

    /// <inheritdoc />
    public async Task<Result<ContactDto>> UpdateAsync(Guid id, ContactInput input, CancellationToken cancellationToken = default)
    {
        var contact = await contacts.GetByIdAsync(id, cancellationToken);
        if (contact is null)
        {
            return Result<ContactDto>.NotFound();
        }

        // Exclude this contact from the uniqueness check so keeping the same email is allowed.
        var errors = await ValidateAsync(input, excludeId: id, cancellationToken);
        if (!errors.IsValid)
        {
            return Result<ContactDto>.Invalid(errors.ToDictionary());
        }

        // The entity is tracked, so mutating it is enough; SaveChanges writes the UPDATE.
        contact.Update(input.FirstName!, input.LastName!, input.Email!, input.Phone, input.Company, input.Notes);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<ContactDto>.Success(contact.ToDto());
    }

    /// <inheritdoc />
    public async Task<Result<ContactDto>> ToggleFavoriteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var contact = await contacts.GetByIdAsync(id, cancellationToken);
        if (contact is null)
        {
            return Result<ContactDto>.NotFound();
        }

        contact.ToggleFavorite();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<ContactDto>.Success(contact.ToDto());
    }

    /// <inheritdoc />
    public async Task<Result<ContactDto>> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var contact = await contacts.GetByIdAsync(id, cancellationToken);
        if (contact is null)
        {
            return Result<ContactDto>.NotFound();
        }

        contacts.Remove(contact);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Returning the deleted contact lets the UI say "Ada Lovelace was deleted."
        return Result<ContactDto>.Success(contact.ToDto());
    }

    /// <inheritdoc />
    public async Task<string?> ValidateEmailAsync(string? email, Guid? excludeId, CancellationToken cancellationToken = default)
    {
        // Cheap format check first; only hit the database for well-formed addresses.
        var formatError = ContactInputValidator.ValidateEmail(email);
        if (formatError is not null)
        {
            return formatError;
        }

        var exists = await contacts.EmailExistsAsync(Contact.NormalizeEmail(email!), excludeId, cancellationToken);
        return exists ? DuplicateEmailMessage : null;
    }

    // ---- Helpers -----------------------------------------------------------------------------

    /// <summary>
    /// Runs the stateless field rules, then (only if the email itself is well-formed) the
    /// database-backed uniqueness rule.
    /// </summary>
    /// <param name="input">Submitted values.</param>
    /// <param name="excludeId">Contact to ignore in the uniqueness check (when editing).</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    private async Task<ValidationErrors> ValidateAsync(ContactInput input, Guid? excludeId, CancellationToken cancellationToken)
    {
        var errors = ContactInputValidator.Validate(input);

        if (!errors.Has(nameof(ContactInput.Email))
            && await contacts.EmailExistsAsync(Contact.NormalizeEmail(input.Email!), excludeId, cancellationToken))
        {
            errors.Add(nameof(ContactInput.Email), DuplicateEmailMessage);
        }

        return errors;
    }
}
