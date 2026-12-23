namespace RazorX.Web.Htmx;

/// <summary>
/// Names of the headers htmx sends with every request it makes.
/// See <see href="https://htmx.org/reference/#request_headers"/>.
/// </summary>
/// <remarks>Prefer the helpers in <see cref="HtmxRequestExtensions"/> over reading these directly.</remarks>
public static class HtmxRequestHeaders
{
    /// <summary>Always <c>"true"</c> on requests made by htmx.</summary>
    public const string Request = "HX-Request";

    /// <summary><c>"true"</c> when the request came from an <c>hx-boost</c>ed link or form (expects a full page).</summary>
    public const string Boosted = "HX-Boosted";

    /// <summary>The browser's current URL when the request was made.</summary>
    public const string CurrentUrl = "HX-Current-URL";

    /// <summary><c>"true"</c> when htmx re-fetches a page for history (back button) after a cache miss.</summary>
    public const string HistoryRestoreRequest = "HX-History-Restore-Request";

    /// <summary>The user's answer to an <c>hx-prompt</c>.</summary>
    public const string Prompt = "HX-Prompt";

    /// <summary>The <c>id</c> of the target element, if it has one.</summary>
    public const string Target = "HX-Target";

    /// <summary>The <c>id</c> of the element that triggered the request, if it has one.</summary>
    public const string Trigger = "HX-Trigger";

    /// <summary>The <c>name</c> of the element that triggered the request, if it has one.</summary>
    public const string TriggerName = "HX-Trigger-Name";
}
