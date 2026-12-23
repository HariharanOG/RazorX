namespace RazorX.Application.Contacts;

/// <summary>
/// Write model for creating or editing a contact, bound straight from an HTML form post.
/// </summary>
/// <remarks>
/// <para>
/// Property names must match the <c>name</c> attributes of the form inputs (the components use
/// <c>nameof(ContactInput.Email)</c> to keep them in sync). Minimal APIs bind it with <c>[FromForm]</c>.
/// </para>
/// <para>
/// Everything is nullable and settable because raw user input is untrusted and incomplete until
/// <see cref="ContactInputValidator"/> has checked it.
/// </para>
/// </remarks>
public sealed class ContactInput
{
    /// <summary>Given name as typed.</summary>
    public string? FirstName { get; set; }

    /// <summary>Family name as typed.</summary>
    public string? LastName { get; set; }

    /// <summary>Email address as typed (not yet normalized).</summary>
    public string? Email { get; set; }

    /// <summary>Phone number as typed.</summary>
    public string? Phone { get; set; }

    /// <summary>Company as typed.</summary>
    public string? Company { get; set; }

    /// <summary>Notes as typed.</summary>
    public string? Notes { get; set; }
}
