namespace RazorX.Web.Htmx;

/// <summary>
/// Helpers for asking "what kind of htmx request is this?" from middleware, filters or endpoints.
/// </summary>
/// <example>
/// <code>if (context.Request.IsHtmxFragmentRequest()) { /* return a partial, not a page */ }</code>
/// </example>
public static class HtmxRequestExtensions
{
    /// <summary>True for any request made by htmx, including boosted navigation.</summary>
    /// <param name="request">The current request.</param>
    public static bool IsHtmx(this HttpRequest request) =>
        request.Headers[HtmxRequestHeaders.Request] == "true";

    /// <summary>True when the request came from an <c>hx-boost</c>ed link or form, which expects a full page.</summary>
    /// <param name="request">The current request.</param>
    public static bool IsHtmxBoosted(this HttpRequest request) =>
        request.Headers[HtmxRequestHeaders.Boosted] == "true";

    /// <summary>True when htmx is re-fetching a page to restore browser history (expects a full page).</summary>
    /// <param name="request">The current request.</param>
    public static bool IsHtmxHistoryRestore(this HttpRequest request) =>
        request.Headers[HtmxRequestHeaders.HistoryRestoreRequest] == "true";

    /// <summary>
    /// True when htmx wants an HTML <em>fragment</em> rather than a full page: an htmx request that is
    /// neither boosted navigation nor a history restore.
    /// </summary>
    /// <param name="request">The current request.</param>
    public static bool IsHtmxFragmentRequest(this HttpRequest request) =>
        request.IsHtmx() && !request.IsHtmxBoosted() && !request.IsHtmxHistoryRestore();

    /// <summary>The <c>id</c> of the element htmx will swap into, if it has one.</summary>
    /// <param name="request">The current request.</param>
    public static string? HtmxTarget(this HttpRequest request) => request.Headers[HtmxRequestHeaders.Target];

    /// <summary>The <c>name</c> of the element that triggered the request, if it has one.</summary>
    /// <param name="request">The current request.</param>
    public static string? HtmxTriggerName(this HttpRequest request) => request.Headers[HtmxRequestHeaders.TriggerName];
}
