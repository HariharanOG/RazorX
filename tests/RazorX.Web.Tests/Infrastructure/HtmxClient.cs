using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RazorX.Web.Tests.Infrastructure;

/// <summary>
/// Wraps an <see cref="HttpClient"/> so tests can make requests the way htmx does in the browser.
/// </summary>
/// <remarks>
/// <list type="bullet">
///   <item>Every request carries <c>HX-Request: true</c>.</item>
///   <item>
///     The antiforgery token is captured from a real page (the <c>hx-headers</c> attribute App.razor puts on
///     &lt;body&gt;) and sent as the <c>RequestVerificationToken</c> header. The matching cookie is kept by the
///     HttpClient's cookie handling.
///   </item>
/// </list>
/// Call <see cref="LoadPageAsync"/> first, exactly like a browser that loads a page before clicking anything.
/// </remarks>
/// <param name="client">A client from <c>TestWebAppFactory.CreateClient()</c> (cookies enabled).</param>
public sealed partial class HtmxClient(HttpClient client)
{
    /// <summary>Antiforgery request token from the last loaded page; null until <see cref="LoadPageAsync"/> runs.</summary>
    private string? _token;

    /// <summary>The underlying client, for plain (non-htmx) requests.</summary>
    public HttpClient Http => client;

    /// <summary>Loads a full page (which also sets the antiforgery cookie) and captures its request token.</summary>
    /// <param name="url">Page URL, e.g. <c>/contacts</c>.</param>
    /// <returns>The page HTML.</returns>
    public async Task<string> LoadPageAsync(string url)
    {
        var html = await client.GetStringAsync(url);
        var match = HxHeaders().Match(html);
        if (match.Success)
        {
            // The attribute value is HTML-encoded JSON: {&quot;RequestVerificationToken&quot;:&quot;...&quot;}
            var json = WebUtility.HtmlDecode(match.Groups["json"].Value);
            _token = JsonSerializer.Deserialize<Dictionary<string, string>>(json)!["RequestVerificationToken"];
        }

        return html;
    }

    /// <summary>Sends an htmx-style GET.</summary>
    /// <param name="url">Fragment URL.</param>
    public Task<HttpResponseMessage> GetAsync(string url) => SendAsync(HttpMethod.Get, url);

    /// <summary>Sends an htmx-style request with optional form fields.</summary>
    /// <param name="method">HTTP method.</param>
    /// <param name="url">Fragment URL.</param>
    /// <param name="form">Form fields, sent as application/x-www-form-urlencoded (like htmx does).</param>
    /// <param name="includeToken">False to simulate a forged request (no antiforgery header).</param>
    /// <returns>The raw response, so tests can check status, headers and body.</returns>
    public Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        IDictionary<string, string>? form = null,
        bool includeToken = true)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("HX-Request", "true");
        if (includeToken && _token is not null)
        {
            request.Headers.Add("RequestVerificationToken", _token);
        }

        if (form is not null)
        {
            request.Content = new FormUrlEncodedContent(form);
        }

        return client.SendAsync(request);
    }

    /// <summary>Finds the hx-headers attribute value on &lt;body&gt;.</summary>
    [GeneratedRegex("hx-headers=\"(?<json>[^\"]+)\"")]
    private static partial Regex HxHeaders();
}
