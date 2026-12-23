namespace RazorX.Web.Htmx;

/// <summary>
/// Names of the response headers the server can send to steer htmx after a request.
/// See <see href="https://htmx.org/reference/#response_headers"/>.
/// </summary>
/// <remarks>Prefer the fluent <see cref="HtmxResponse"/> API (<c>Response.Htmx()</c>) over setting these directly.</remarks>
public static class HtmxResponseHeaders
{
    /// <summary>Client-side navigation to a URL, like clicking a boosted link (no full reload).</summary>
    public const string Location = "HX-Location";

    /// <summary>Pushes a new URL onto the browser history.</summary>
    public const string PushUrl = "HX-Push-Url";

    /// <summary>Full-page redirect (browser reload).</summary>
    public const string Redirect = "HX-Redirect";

    /// <summary><c>"true"</c> makes the browser reload the whole page.</summary>
    public const string Refresh = "HX-Refresh";

    /// <summary>Replaces the current URL in the address bar without adding a history entry.</summary>
    public const string ReplaceUrl = "HX-Replace-Url";

    /// <summary>Overrides the element's <c>hx-swap</c> for this response (e.g. <c>"none"</c>).</summary>
    public const string Reswap = "HX-Reswap";

    /// <summary>Overrides the element's <c>hx-target</c> with a CSS selector for this response.</summary>
    public const string Retarget = "HX-Retarget";

    /// <summary>Overrides <c>hx-select</c>: picks which part of the response to swap in.</summary>
    public const string Reselect = "HX-Reselect";

    /// <summary>Raises client-side events as soon as the response arrives (JSON: <c>{"eventName": detail}</c>).</summary>
    public const string Trigger = "HX-Trigger";

    /// <summary>Raises client-side events after the settle step.</summary>
    public const string TriggerAfterSettle = "HX-Trigger-After-Settle";

    /// <summary>Raises client-side events after the swap step.</summary>
    public const string TriggerAfterSwap = "HX-Trigger-After-Swap";
}
