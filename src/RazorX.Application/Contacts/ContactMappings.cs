using RazorX.Domain.Contacts;

namespace RazorX.Application.Contacts;

/// <summary>
/// Hand-written conversions between the entity, the read model and the write model.
/// </summary>
/// <remarks>
/// Explicit mapping (no AutoMapper) keeps it obvious which fields flow where, and the compiler
/// tells you when a new property is not mapped.
/// </remarks>
public static class ContactMappings
{
    /// <summary>Entity → read model, for displaying a contact.</summary>
    /// <param name="contact">The entity.</param>
    /// <returns>An immutable <see cref="ContactDto"/>.</returns>
    public static ContactDto ToDto(this Contact contact) => new(
        contact.Id,
        contact.FirstName,
        contact.LastName,
        contact.Email,
        contact.Phone,
        contact.Company,
        contact.Notes,
        contact.IsFavorite,
        contact.CreatedAtUtc,
        contact.UpdatedAtUtc);

    /// <summary>Read model → write model, for pre-filling an edit form with the current values.</summary>
    /// <param name="contact">The contact being edited.</param>
    /// <returns>A <see cref="ContactInput"/> populated from <paramref name="contact"/>.</returns>
    public static ContactInput ToInput(this ContactDto contact) => new()
    {
        FirstName = contact.FirstName,
        LastName = contact.LastName,
        Email = contact.Email,
        Phone = contact.Phone,
        Company = contact.Company,
        Notes = contact.Notes,
    };
}
