using System.Net;
using System.Text.RegularExpressions;
using RazorX.Web.Tests.Infrastructure;

namespace RazorX.Web.Tests;

/// <summary>
/// Integration tests for the contacts htmx endpoints (<c>/hx/contacts/...</c>), going through the real
/// pipeline: antiforgery, status codes, HX-* response headers and the returned fragments.
/// </summary>
/// <remarks>All tests in this class share one app/database (class fixture), so each creates contacts with unique emails.</remarks>
public sealed partial class ContactEndpointTests(TestWebAppFactory factory) : IClassFixture<TestWebAppFactory>
{
    /// <summary>Creates an <see cref="HtmxClient"/> that has loaded /contacts, so it holds a valid antiforgery cookie and token.</summary>
    private async Task<HtmxClient> CreateClientAsync()
    {
        var client = new HtmxClient(factory.CreateClient());
        await client.LoadPageAsync("/contacts");
        return client;
    }

    /// <summary>Builds form fields for create/update requests.</summary>
    private static Dictionary<string, string> ContactForm(string email, string first = "Test", string last = "Person") => new()
    {
        ["FirstName"] = first,
        ["LastName"] = last,
        ["Email"] = email,
    };

    /// <summary>Searches via the rows fragment and returns the id of the first matching row.</summary>
    private static async Task<Guid> FindContactIdAsync(HtmxClient client, string search)
    {
        var html = await (await client.GetAsync($"/hx/contacts/rows?q={Uri.EscapeDataString(search)}")).Content.ReadAsStringAsync();
        return Guid.Parse(RowId().Match(html).Groups["id"].Value);
    }

    /// <summary>Search returns bare rows (no layout) and tells htmx to update the address bar.</summary>
    [Fact]
    public async Task Rows_fragment_has_no_layout_and_syncs_the_url()
    {
        var client = await CreateClientAsync();

        var response = await client.GetAsync("/hx/contacts/rows?q=lovelace");
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("<html", html);
        Assert.Contains("Ada Lovelace", html);
        Assert.Equal("/contacts?q=lovelace", response.Header("HX-Replace-Url"));
    }

    /// <summary>Pages after the first ("Load more") leave the URL alone.</summary>
    [Fact]
    public async Task Load_more_pages_do_not_change_the_url()
    {
        var client = await CreateClientAsync();

        var response = await client.GetAsync("/hx/contacts/rows?page=2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(response.Header("HX-Replace-Url"));
    }

    /// <summary>CSRF protection covers both form posts and body-less requests such as DELETE.</summary>
    [Fact]
    public async Task State_changing_requests_without_antiforgery_token_are_rejected()
    {
        var client = await CreateClientAsync();
        var id = await FindContactIdAsync(client, "turing");

        var post = await client.SendAsync(HttpMethod.Post, "/hx/contacts", ContactForm("csrf@example.com"), includeToken: false);
        var delete = await client.SendAsync(HttpMethod.Delete, $"/hx/contacts/{id}", includeToken: false);

        Assert.Equal(HttpStatusCode.BadRequest, post.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, delete.StatusCode);
    }

    /// <summary>Invalid input returns 422 with the form re-rendered, showing the errors.</summary>
    [Fact]
    public async Task Create_with_invalid_input_returns_422_and_the_form_with_errors()
    {
        var client = await CreateClientAsync();

        var response = await client.SendAsync(HttpMethod.Post, "/hx/contacts", ContactForm("not-an-email", first: ""));
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("<form", html);
        Assert.Contains("First name is required.", html);
        Assert.Contains("Enter a valid email address.", html);
    }

    /// <summary>Valid input returns 204 with events to refresh lists, close the modal and show a toast.</summary>
    [Fact]
    public async Task Create_with_valid_input_returns_204_and_htmx_triggers()
    {
        var client = await CreateClientAsync();

        var response = await client.SendAsync(HttpMethod.Post, "/hx/contacts", ContactForm("new.person@example.com", "New", "Person"));
        var trigger = response.Header("HX-Trigger");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.NotNull(trigger);
        Assert.Contains("contactsChanged", trigger);
        Assert.Contains("closeModal", trigger);
        Assert.Contains("New Person was added.", trigger);
    }

    /// <summary>Inline validation returns only the feedback element: an error for a taken email, empty for a free one.</summary>
    [Fact]
    public async Task Validate_email_returns_feedback_fragment()
    {
        var client = await CreateClientAsync();

        var taken = await client.SendAsync(HttpMethod.Post, "/hx/contacts/validate/email", new Dictionary<string, string> { ["Email"] = "GRACE.hopper@example.com" });
        var free = await client.SendAsync(HttpMethod.Post, "/hx/contacts/validate/email", new Dictionary<string, string> { ["Email"] = "free@example.com" });

        var takenHtml = await taken.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var freeHtml = await free.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("id=\"Email-feedback\"", takenHtml);
        Assert.Contains("already uses this email", takenHtml);
        Assert.DoesNotContain("data-invalid", freeHtml);
    }

    /// <summary>Click-to-edit: edit row, 422 on bad input, read-only row on success.</summary>
    [Fact]
    public async Task Inline_row_edit_round_trip()
    {
        var client = await CreateClientAsync();
        await client.SendAsync(HttpMethod.Post, "/hx/contacts", ContactForm("inline.edit@example.com", "Inline", "Edit"));
        var id = await FindContactIdAsync(client, "inline.edit");

        var editRow = await (await client.GetAsync($"/hx/contacts/{id}/row/edit")).Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var invalid = await client.SendAsync(HttpMethod.Put, $"/hx/contacts/{id}/row", ContactForm("bad", "Inline", "Edit"));
        var valid = await client.SendAsync(HttpMethod.Put, $"/hx/contacts/{id}/row", ContactForm("inline.edit@example.com", "Renamed", "Edit"));
        var validHtml = await valid.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Contains("name=\"FirstName\"", editRow);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
        Assert.Contains("Renamed Edit", validHtml);
        Assert.DoesNotContain("<input", validHtml);
    }

    /// <summary>PATCH favorite returns just the re-rendered button in its new state.</summary>
    [Fact]
    public async Task Toggle_favorite_returns_updated_button()
    {
        var client = await CreateClientAsync();
        await client.SendAsync(HttpMethod.Post, "/hx/contacts", ContactForm("fav@example.com", "Fav", "Orite"));
        var id = await FindContactIdAsync(client, "fav@");

        var html = await (await client.SendAsync(HttpMethod.Patch, $"/hx/contacts/{id}/favorite")).Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Contains("aria-pressed=\"true\"", html);
    }

    /// <summary>Deleting from the table returns an empty 200 (row removed) and refreshes the count.</summary>
    [Fact]
    public async Task Delete_from_table_returns_empty_200_and_count_trigger()
    {
        var client = await CreateClientAsync();
        await client.SendAsync(HttpMethod.Post, "/hx/contacts", ContactForm("delete.me@example.com", "Delete", "Me"));
        var id = await FindContactIdAsync(client, "delete.me");

        var response = await client.SendAsync(HttpMethod.Delete, $"/hx/contacts/{id}");
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(body);
        Assert.Contains("contactCountChanged", response.Header("HX-Trigger"));
    }

    /// <summary>Deleting from the details page navigates back to the list via HX-Location.</summary>
    [Fact]
    public async Task Delete_from_details_navigates_with_hx_location()
    {
        var client = await CreateClientAsync();
        await client.SendAsync(HttpMethod.Post, "/hx/contacts", ContactForm("navigate@example.com", "Navi", "Gate"));
        var id = await FindContactIdAsync(client, "navigate@");

        var response = await client.SendAsync(HttpMethod.Delete, $"/hx/contacts/{id}?navigate=true");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("/contacts", response.Header("HX-Location"));
    }

    /// <summary>A missing contact gives a bare 404 with a toast, never the full 404 page inside a fragment.</summary>
    [Fact]
    public async Task Missing_contact_fragment_returns_bare_404_with_toast_not_the_error_page()
    {
        var client = await CreateClientAsync();

        var response = await client.GetAsync($"/hx/contacts/{Guid.NewGuid()}/row");
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("<html", body);
        Assert.Contains("showToast", response.Header("HX-Trigger"));
    }

    /// <summary>Extracts the contact id from a row's <c>id="contact-{guid}"</c> attribute.</summary>
    [GeneratedRegex("<tr id=\"contact-(?<id>[0-9a-f-]{36})\"")]
    private static partial Regex RowId();
}
