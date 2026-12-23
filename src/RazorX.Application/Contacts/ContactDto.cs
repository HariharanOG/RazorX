namespace RazorX.Application.Contacts;

/// <summary>
/// Read model for a contact: the immutable shape handed to the presentation layer.
/// </summary>
/// <remarks>
/// Views never receive the <c>Contact</c> entity itself. That keeps domain behaviour out of the UI,
/// avoids accidental lazy-loading/tracking issues, and lets the view model evolve independently.
/// Create one with <see cref="ContactMappings.ToDto"/>.
/// </remarks>
/// <param name="Id">Contact id.</param>
/// <param name="FirstName">Given name.</param>
/// <param name="LastName">Family name.</param>
/// <param name="Email">Normalized email address.</param>
/// <param name="Phone">Optional phone number.</param>
/// <param name="Company">Optional company.</param>
/// <param name="Notes">Optional notes.</param>
/// <param name="IsFavorite">Whether the contact is starred.</param>
/// <param name="CreatedAtUtc">When the contact was created.</param>
/// <param name="UpdatedAtUtc">When the contact was last edited, if ever.</param>
public sealed record ContactDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string? Company,
    string? Notes,
    bool IsFavorite,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc)
{
    /// <summary>"First Last", for display.</summary>
    public string FullName => $"{FirstName} {LastName}";

    /// <summary>Two-letter initials for avatar placeholders, e.g. "AL" for Ada Lovelace.</summary>
    public string Initials => $"{FirstName[..1]}{LastName[..1]}".ToUpperInvariant();
}
