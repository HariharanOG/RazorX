namespace RazorX.Web.Tests.Infrastructure;

/// <summary>Assertion helpers for responses.</summary>
public static class HttpResponseMessageExtensions
{
    /// <summary>Reads a response header (e.g. <c>HX-Trigger</c>) as a single string.</summary>
    /// <param name="response">The response.</param>
    /// <param name="name">Header name.</param>
    /// <returns>The value (multiple values joined with commas), or null if absent.</returns>
    public static string? Header(this HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : null;
}
