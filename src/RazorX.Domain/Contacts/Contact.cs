using RazorX.Domain.Common;

namespace RazorX.Domain.Contacts;

/// <summary>
/// A person in the address book. This is the sample aggregate the demo is built around.
/// </summary>
/// <remarks>
/// <para>
/// All setters are private: state only changes through <see cref="Create"/>, <see cref="Update"/> and
/// <see cref="ToggleFavorite"/>. That guarantees every <see cref="Contact"/> in memory is valid
/// (required fields present, lengths respected, email normalized), no matter who created it.
/// </para>
/// <para>
/// The length constants are the single source of truth: the EF configuration uses them for column
/// sizes and the Application validator uses them for error messages.
/// </para>
/// </remarks>
public sealed class Contact : AuditableEntity
{
    // ---- Field limits (shared with EF configuration and input validation) ---------------------

    /// <summary>Maximum length of <see cref="FirstName"/> and <see cref="LastName"/>.</summary>
    public const int NameMaxLength = 100;

    /// <summary>Maximum length of <see cref="Email"/>.</summary>
    public const int EmailMaxLength = 256;

    /// <summary>Maximum length of <see cref="Phone"/>.</summary>
    public const int PhoneMaxLength = 32;

    /// <summary>Maximum length of <see cref="Company"/>.</summary>
    public const int CompanyMaxLength = 100;

    /// <summary>Maximum length of <see cref="Notes"/>.</summary>
    public const int NotesMaxLength = 1000;

    // ---- Construction -------------------------------------------------------------------------

    /// <summary>Parameterless constructor for EF Core materialization only. Use <see cref="Create"/>.</summary>
    private Contact()
    {
    }

    // ---- State --------------------------------------------------------------------------------

    /// <summary>Given name (required, trimmed).</summary>
    public string FirstName { get; private set; } = string.Empty;

    /// <summary>Family name (required, trimmed).</summary>
    public string LastName { get; private set; } = string.Empty;

    /// <summary>Email address, always stored trimmed and lower-case. Unique across contacts.</summary>
    public string Email { get; private set; } = string.Empty;

    /// <summary>Optional phone number, free-form.</summary>
    public string? Phone { get; private set; }

    /// <summary>Optional company / organization name.</summary>
    public string? Company { get; private set; }

    /// <summary>Optional free-text notes.</summary>
    public string? Notes { get; private set; }

    /// <summary>Whether the contact is starred. Favorites sort to the top of the list.</summary>
    public bool IsFavorite { get; private set; }

    /// <summary>"First Last". Computed, not stored.</summary>
    public string FullName => $"{FirstName} {LastName}";

    // ---- Behaviour ----------------------------------------------------------------------------

    /// <summary>Creates a new, valid contact.</summary>
    /// <param name="firstName">Given name (required).</param>
    /// <param name="lastName">Family name (required).</param>
    /// <param name="email">Email address (required; normalized to lower-case).</param>
    /// <param name="phone">Optional phone number.</param>
    /// <param name="company">Optional company.</param>
    /// <param name="notes">Optional notes.</param>
    /// <returns>The new contact with a fresh <see cref="Entity.Id"/>.</returns>
    /// <exception cref="DomainException">A required value is missing or a value is too long.</exception>
    public static Contact Create(
        string firstName,
        string lastName,
        string email,
        string? phone = null,
        string? company = null,
        string? notes = null)
    {
        var contact = new Contact();
        contact.Update(firstName, lastName, email, phone, company, notes);
        return contact;
    }

    /// <summary>Replaces all editable details. Optional values passed as null/blank are cleared.</summary>
    /// <exception cref="DomainException">A required value is missing or a value is too long.</exception>
    public void Update(string firstName, string lastName, string email, string? phone, string? company, string? notes)
    {
        FirstName = Guard.Required(firstName, nameof(FirstName), NameMaxLength);
        LastName = Guard.Required(lastName, nameof(LastName), NameMaxLength);
        Email = NormalizeEmail(Guard.Required(email, nameof(Email), EmailMaxLength));
        Phone = Guard.Optional(phone, nameof(Phone), PhoneMaxLength);
        Company = Guard.Optional(company, nameof(Company), CompanyMaxLength);
        Notes = Guard.Optional(notes, nameof(Notes), NotesMaxLength);
    }

    /// <summary>Stars or un-stars the contact.</summary>
    public void ToggleFavorite() => IsFavorite = !IsFavorite;

    /// <summary>
    /// Canonical form of an email address (trimmed, lower-case). Use it before any comparison so
    /// "Ada@Example.com " and "ada@example.com" are treated as the same address.
    /// </summary>
    /// <param name="email">Raw email address.</param>
    /// <returns>The normalized email address.</returns>
    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
