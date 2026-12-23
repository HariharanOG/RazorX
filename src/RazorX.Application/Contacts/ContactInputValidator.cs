using System.Net.Mail;
using System.Text.RegularExpressions;
using RazorX.Application.Common;
using RazorX.Domain.Contacts;

namespace RazorX.Application.Contacts;

/// <summary>
/// Checks a <see cref="ContactInput"/> and produces friendly, per-field messages.
/// </summary>
/// <remarks>
/// <para>
/// This runs <em>before</em> the domain is touched so users get all their mistakes at once, worded for
/// humans. The <see cref="Contact"/> entity still guards its own invariants as a safety net.
/// </para>
/// <para>
/// Only stateless rules live here. Rules that need the database (email uniqueness) are checked by
/// <see cref="ContactService"/>.
/// </para>
/// </remarks>
public static partial class ContactInputValidator
{
    /// <summary>Validates every field of the input.</summary>
    /// <param name="input">The submitted form values.</param>
    /// <returns>The collected errors; check <see cref="ValidationErrors.IsValid"/>.</returns>
    public static ValidationErrors Validate(ContactInput input)
    {
        var errors = new ValidationErrors();
        errors.AddIfNotNull(nameof(ContactInput.FirstName), Required(input.FirstName, "First name", Contact.NameMaxLength));
        errors.AddIfNotNull(nameof(ContactInput.LastName), Required(input.LastName, "Last name", Contact.NameMaxLength));
        errors.AddIfNotNull(nameof(ContactInput.Email), ValidateEmail(input.Email));
        errors.AddIfNotNull(nameof(ContactInput.Phone), ValidatePhone(input.Phone));
        errors.AddIfNotNull(nameof(ContactInput.Company), MaxLength(input.Company, "Company", Contact.CompanyMaxLength));
        errors.AddIfNotNull(nameof(ContactInput.Notes), MaxLength(input.Notes, "Notes", Contact.NotesMaxLength));
        return errors;
    }

    /// <summary>
    /// Checks that an email is present, not too long and well-formed. Uniqueness is <em>not</em>
    /// checked here (see <see cref="ContactService.ValidateEmailAsync"/>).
    /// </summary>
    /// <param name="email">Raw email value.</param>
    /// <returns>An error message, or <c>null</c> if the format is valid.</returns>
    public static string? ValidateEmail(string? email)
    {
        var required = Required(email, "Email", Contact.EmailMaxLength);
        if (required is not null)
        {
            return required;
        }

        // MailAddress accepts display-name forms like "Ada <ada@x.com>"; requiring the parsed address to equal
        // the input rejects those. Requiring a dot rejects "ada@localhost", which is never wanted here.
        var trimmed = email!.Trim();
        return MailAddress.TryCreate(trimmed, out var parsed) && parsed.Address == trimmed && trimmed.Contains('.')
            ? null
            : "Enter a valid email address.";
    }

    /// <summary>Optional phone: if present, must be short enough and contain only phone-ish characters.</summary>
    private static string? ValidatePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return null;
        }

        return MaxLength(phone, "Phone", Contact.PhoneMaxLength)
            ?? (PhonePattern().IsMatch(phone.Trim()) ? null : "Phone may only contain digits, spaces and + - ( ).");
    }

    /// <summary>Rule: value must be non-blank and within <paramref name="maxLength"/>.</summary>
    private static string? Required(string? value, string label, int maxLength) =>
        string.IsNullOrWhiteSpace(value) ? $"{label} is required." : MaxLength(value, label, maxLength);

    /// <summary>Rule: if present, the trimmed value must be within <paramref name="maxLength"/>.</summary>
    private static string? MaxLength(string? value, string label, int maxLength) =>
        value is not null && value.Trim().Length > maxLength ? $"{label} must be {maxLength} characters or fewer." : null;

    /// <summary>Digits, spaces, plus, minus, parentheses and dots. Compiled at build time by the regex source generator.</summary>
    [GeneratedRegex(@"^[0-9+\-() .]+$")]
    private static partial Regex PhonePattern();
}
