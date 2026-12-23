using System.Net;
using RazorX.Web.Tests.Infrastructure;

namespace RazorX.Web.Tests;

/// <summary>
/// Integration tests for full pages: the HTML shell (htmx, antiforgery, assets), the contacts page and
/// 404 handling. Requests are plain browser-style GETs (no htmx headers).
/// </summary>
public sealed class PageTests(TestWebAppFactory factory) : IClassFixture<TestWebAppFactory>
{
    /// <summary>The shell boosts navigation, carries the antiforgery header, loads fingerprinted assets and does not load blazor.web.js.</summary>
    [Fact]
    public async Task Home_page_is_a_boosted_htmx_page_without_blazor_js()
    {
        var html = await factory.CreateClient().GetStringAsync("/", TestContext.Current.CancellationToken);

        Assert.Contains("hx-boost=\"true\"", html);
        Assert.Contains("hx-headers=", html);
        Assert.Matches(@"lib/htmx/htmx\.min\.[a-z0-9]+\.js", html);
        Assert.Matches(@"css/app\.[a-z0-9]+\.css", html);
        Assert.DoesNotContain("blazor.web.js", html);
    }

    /// <summary>The front-end build ran: the compiled Tailwind + daisyUI stylesheet is served.</summary>
    [Fact]
    public async Task Compiled_tailwind_stylesheet_is_served()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/css/app.css", TestContext.Current.CancellationToken);
        var css = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("tailwindcss", css);
        Assert.Contains(".btn", css); // daisyUI component class
    }

    /// <summary>The list shows one page (10 seeded rows) plus the "Load more" row.</summary>
    [Fact]
    public async Task Contacts_page_renders_first_page_and_load_more()
    {
        var html = await factory.CreateClient().GetStringAsync("/contacts", TestContext.Current.CancellationToken);

        Assert.Equal(10, html.Split("<tr id=\"contact-").Length - 1);
        Assert.Contains("id=\"load-more\"", html);
    }

    /// <summary>?q= pre-filters the first render, so a refreshed or shared search URL works.</summary>
    [Fact]
    public async Task Contacts_page_honours_search_query_string()
    {
        var html = await factory.CreateClient().GetStringAsync("/contacts?q=hopper", TestContext.Current.CancellationToken);

        Assert.Contains("Grace Hopper", html);
        Assert.DoesNotContain("Alan Turing", html);
    }

    /// <summary>An unknown URL renders the friendly 404 page with a 404 status.</summary>
    [Fact]
    public async Task Unknown_page_returns_404_page()
    {
        var response = await factory.CreateClient().GetAsync("/does-not-exist", TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Page not found", html);
    }

    /// <summary>A details URL for a missing contact renders the 404 page (NavigationManager.NotFound).</summary>
    [Fact]
    public async Task Missing_contact_details_returns_404_page()
    {
        var response = await factory.CreateClient().GetAsync($"/contacts/{Guid.NewGuid()}", TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Page not found", html);
    }
}
