using RazorX.Application.Common;
using RazorX.Application.Contacts;
using RazorX.Application.Tests.Fakes;
using RazorX.Domain.Contacts;

namespace RazorX.Application.Tests.Contacts;

/// <summary>
/// Unit tests for <see cref="ContactService"/>, using <see cref="InMemoryContactRepository"/> as both
/// the repository and the unit of work. These cover the use-case logic: validation, uniqueness,
/// not-found handling and committing.
/// </summary>
/// <remarks>xUnit creates a new instance per test, so each test gets a fresh, empty repository.</remarks>
public sealed class ContactServiceTests
{
    private readonly InMemoryContactRepository _repository = new();
    private readonly ContactService _service;

    /// <summary>Wires the service to the fake (which plays both repository and unit of work).</summary>
    public ContactServiceTests()
    {
        _service = new ContactService(_repository, _repository);
    }

    /// <summary>A valid input; pass a different email to avoid uniqueness clashes.</summary>
    private static ContactInput ValidInput(string email = "grace@example.com") => new()
    {
        FirstName = "Grace",
        LastName = "Hopper",
        Email = email,
        Phone = "+1 202 555 0102",
    };

    // ---- Create ------------------------------------------------------------------------------

    /// <summary>Valid input is saved exactly once and returned as a DTO.</summary>
    [Fact]
    public async Task CreateAsync_saves_a_valid_contact()
    {
        var result = await _service.CreateAsync(ValidInput(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("Grace Hopper", result.Value.FullName);
        Assert.Single(_repository.Contacts);
        Assert.Equal(1, _repository.SaveCount);
    }

    /// <summary>Every bad field is reported at once, and nothing is saved.</summary>
    [Fact]
    public async Task CreateAsync_returns_field_errors_for_invalid_input()
    {
        var input = new ContactInput { FirstName = "", LastName = "Hopper", Email = "not-an-email", Phone = "call me" };

        var result = await _service.CreateAsync(input, TestContext.Current.CancellationToken);

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Contains(nameof(ContactInput.FirstName), result.Errors.Keys);
        Assert.Contains(nameof(ContactInput.Email), result.Errors.Keys);
        Assert.Contains(nameof(ContactInput.Phone), result.Errors.Keys);
        Assert.Empty(_repository.Contacts);
        Assert.Equal(0, _repository.SaveCount);
    }

    /// <summary>Uniqueness compares normalized emails, so case and whitespace don't sneak duplicates in.</summary>
    [Fact]
    public async Task CreateAsync_rejects_duplicate_email_regardless_of_case()
    {
        _repository.Contacts.Add(Contact.Create("Grace", "Hopper", "grace@example.com"));

        var result = await _service.CreateAsync(ValidInput("  GRACE@example.com "), TestContext.Current.CancellationToken);

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal(ContactService.DuplicateEmailMessage, result.Errors[nameof(ContactInput.Email)].Single());
    }

    // ---- Update ------------------------------------------------------------------------------

    /// <summary>Updating a missing contact returns NotFound rather than throwing.</summary>
    [Fact]
    public async Task UpdateAsync_returns_not_found_for_unknown_contact()
    {
        var result = await _service.UpdateAsync(Guid.NewGuid(), ValidInput(), TestContext.Current.CancellationToken);

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    /// <summary>A contact keeping its own email isn't flagged as a duplicate of itself.</summary>
    [Fact]
    public async Task UpdateAsync_allows_keeping_the_same_email()
    {
        var existing = Contact.Create("Grace", "Hopper", "grace@example.com");
        _repository.Contacts.Add(existing);

        var input = ValidInput();
        input.Company = "US Navy";
        var result = await _service.UpdateAsync(existing.Id, input, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("US Navy", existing.Company);
    }

    // ---- Favorite / delete -------------------------------------------------------------------

    /// <summary>Toggling favorite changes the entity and commits.</summary>
    [Fact]
    public async Task ToggleFavoriteAsync_flips_and_saves()
    {
        var existing = Contact.Create("Grace", "Hopper", "grace@example.com");
        _repository.Contacts.Add(existing);

        var result = await _service.ToggleFavoriteAsync(existing.Id, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.IsFavorite);
        Assert.Equal(1, _repository.SaveCount);
    }

    /// <summary>Delete removes the contact.</summary>
    [Fact]
    public async Task DeleteAsync_removes_the_contact()
    {
        var existing = Contact.Create("Grace", "Hopper", "grace@example.com");
        _repository.Contacts.Add(existing);

        var result = await _service.DeleteAsync(existing.Id, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Empty(_repository.Contacts);
    }

    // ---- Inline email validation -------------------------------------------------------------

    /// <summary>The single-field check covers required, format, uniqueness and the valid case.</summary>
    [Theory]
    [InlineData(null, "Email is required.")]
    [InlineData("nope", "Enter a valid email address.")]
    [InlineData("taken@example.com", ContactService.DuplicateEmailMessage)]
    [InlineData("free@example.com", null)]
    public async Task ValidateEmailAsync_checks_format_and_uniqueness(string? email, string? expected)
    {
        _repository.Contacts.Add(Contact.Create("Taken", "Person", "taken@example.com"));

        var error = await _service.ValidateEmailAsync(email, excludeId: null, TestContext.Current.CancellationToken);

        Assert.Equal(expected, error);
    }

    // ---- Search ------------------------------------------------------------------------------

    /// <summary>Out-of-range page numbers and sizes are clamped instead of failing.</summary>
    [Fact]
    public async Task SearchAsync_clamps_paging_arguments()
    {
        for (var i = 0; i < 3; i++)
        {
            _repository.Contacts.Add(Contact.Create($"First{i}", $"Last{i}", $"p{i}@example.com"));
        }

        var result = await _service.SearchAsync(null, page: 0, pageSize: 1000, TestContext.Current.CancellationToken);

        Assert.Equal(1, result.Page);
        Assert.Equal(ContactService.MaxPageSize, result.PageSize);
        Assert.Equal(3, result.Items.Count);
        Assert.False(result.HasNextPage);
    }
}
