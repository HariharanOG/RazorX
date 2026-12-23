using RazorX.Domain.Common;
using RazorX.Domain.Contacts;

namespace RazorX.Domain.Tests.Contacts;

/// <summary>
/// Unit tests for the <see cref="Contact"/> entity: creation, normalization, invariants and behaviour.
/// Pure in-memory tests, with no database and no DI.
/// </summary>
public sealed class ContactTests
{
    /// <summary>Create trims whitespace, turns blank optionals into null and lower-cases the email.</summary>
    [Fact]
    public void Create_trims_values_and_normalizes_email()
    {
        var contact = Contact.Create("  Ada ", " Lovelace ", "  Ada.Lovelace@Example.COM ", " ", "  Engines ");

        Assert.Equal("Ada", contact.FirstName);
        Assert.Equal("Lovelace", contact.LastName);
        Assert.Equal("ada.lovelace@example.com", contact.Email);
        Assert.Null(contact.Phone);
        Assert.Equal("Engines", contact.Company);
        Assert.Equal("Ada Lovelace", contact.FullName);
        Assert.NotEqual(Guid.Empty, contact.Id);
    }

    /// <summary>Each required field, when blank, causes a <see cref="DomainException"/>.</summary>
    [Theory]
    [InlineData("", "Lovelace", "ada@example.com")]
    [InlineData("Ada", " ", "ada@example.com")]
    [InlineData("Ada", "Lovelace", "")]
    public void Create_rejects_missing_required_values(string first, string last, string email)
    {
        Assert.Throws<DomainException>(() => Contact.Create(first, last, email));
    }

    /// <summary>Values over the max length are rejected, and the message names the limit.</summary>
    [Fact]
    public void Create_rejects_values_that_are_too_long()
    {
        var tooLong = new string('a', Contact.NameMaxLength + 1);

        var ex = Assert.Throws<DomainException>(() => Contact.Create(tooLong, "Lovelace", "ada@example.com"));
        Assert.Contains("100", ex.Message);
    }

    /// <summary>ToggleFavorite flips the flag both ways.</summary>
    [Fact]
    public void ToggleFavorite_flips_the_flag()
    {
        var contact = Contact.Create("Ada", "Lovelace", "ada@example.com");

        contact.ToggleFavorite();
        Assert.True(contact.IsFavorite);

        contact.ToggleFavorite();
        Assert.False(contact.IsFavorite);
    }

    /// <summary>Update replaces every editable field, including clearing optionals.</summary>
    [Fact]
    public void Update_replaces_all_details()
    {
        var contact = Contact.Create("Ada", "Lovelace", "ada@example.com", "123", "Engines", "notes");

        contact.Update("Augusta", "King", "augusta@example.com", null, null, null);

        Assert.Equal("Augusta King", contact.FullName);
        Assert.Equal("augusta@example.com", contact.Email);
        Assert.Null(contact.Phone);
        Assert.Null(contact.Company);
        Assert.Null(contact.Notes);
    }

    /// <summary>The audit timestamps (normally set by an EF interceptor) are set through the Mark* methods.</summary>
    [Fact]
    public void Audit_timestamps_are_set_through_mark_methods()
    {
        var contact = Contact.Create("Ada", "Lovelace", "ada@example.com");
        var now = new DateTime(2025, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        contact.MarkCreated(now);
        contact.MarkUpdated(now.AddHours(1));

        Assert.Equal(now, contact.CreatedAtUtc);
        Assert.Equal(now.AddHours(1), contact.UpdatedAtUtc);
    }
}
