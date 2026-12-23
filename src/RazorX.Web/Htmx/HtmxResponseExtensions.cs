namespace RazorX.Web.Htmx;

/// <summary>Entry point for the fluent htmx response API.</summary>
public static class HtmxResponseExtensions
{
    /// <summary>Starts writing htmx response headers for this response.</summary>
    /// <param name="response">The current response (<c>HttpContext.Response</c>).</param>
    /// <returns>A lightweight <see cref="HtmxResponse"/> writer; safe to call as often as you like.</returns>
    public static HtmxResponse Htmx(this HttpResponse response) => new(response);
}
