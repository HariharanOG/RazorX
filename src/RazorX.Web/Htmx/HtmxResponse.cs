using System.Text.Json;

namespace RazorX.Web.Htmx;

/// <summary>
/// Fluent writer for htmx response headers. Get one with <c>HttpContext.Response.Htmx()</c>.
/// </summary>
/// <remarks>
/// <para>
/// Triggered events accumulate per request, so several calls (even from different places) produce a
/// single, merged <c>HX-Trigger</c> JSON header.
/// </para>
/// <para>
/// Headers must be set before the response body starts; endpoints set them and then return a result.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// http.Response.Htmx()
///     .Trigger("contactsChanged")              // components listening for it refresh themselves
///     .Toast("Saved", ToastLevel.Success)      // app extension, see HtmxResponseAppExtensions
///     .ReplaceUrl("/contacts?q=ada");
/// // => HX-Trigger: {"contactsChanged":null,"showToast":{"message":"Saved","level":"success"}}
/// </code>
/// </example>
public sealed class HtmxResponse
{
    /// <summary>Key for the per-request event dictionaries stored in <see cref="HttpContext.Items"/>.</summary>
    private static readonly object TriggersKey = new();

    /// <summary>camelCase JSON so C# anonymous objects become idiomatic JS event details.</summary>
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpResponse _response;

    /// <summary>Use <see cref="HtmxResponseExtensions.Htmx"/> instead.</summary>
    internal HtmxResponse(HttpResponse response) => _response = response;

    // ---- Events -----------------------------------------------------------------------------

    /// <summary>
    /// Raises a client-side event as soon as the response arrives. It is dispatched on the element that
    /// made the request and bubbles up to <c>document</c>, so listen with <c>hx-trigger="name from:body"</c>.
    /// </summary>
    /// <param name="eventName">Event name, e.g. <c>"contactsChanged"</c>. Avoid colons.</param>
    /// <param name="detail">Optional payload, serialized to JSON and available as <c>event.detail</c>.</param>
    /// <returns>This instance, for chaining.</returns>
    public HtmxResponse Trigger(string eventName, object? detail = null) =>
        AddTrigger(HtmxResponseHeaders.Trigger, eventName, detail);

    /// <summary>Like <see cref="Trigger"/>, but raised after htmx has swapped the new content in.</summary>
    /// <param name="eventName">Event name.</param>
    /// <param name="detail">Optional JSON payload.</param>
    /// <returns>This instance, for chaining.</returns>
    public HtmxResponse TriggerAfterSwap(string eventName, object? detail = null) =>
        AddTrigger(HtmxResponseHeaders.TriggerAfterSwap, eventName, detail);

    /// <summary>Like <see cref="Trigger"/>, but raised after the settle step (CSS transitions finished).</summary>
    /// <param name="eventName">Event name.</param>
    /// <param name="detail">Optional JSON payload.</param>
    /// <returns>This instance, for chaining.</returns>
    public HtmxResponse TriggerAfterSettle(string eventName, object? detail = null) =>
        AddTrigger(HtmxResponseHeaders.TriggerAfterSettle, eventName, detail);

    // ---- Navigation -------------------------------------------------------------------------

    /// <summary>Client-side navigation to <paramref name="url"/>, like a boosted link (no full page reload).</summary>
    /// <param name="url">Local URL to navigate to.</param>
    /// <returns>This instance, for chaining.</returns>
    public HtmxResponse Location(string url) => Set(HtmxResponseHeaders.Location, url);

    /// <summary>Full page redirect to <paramref name="url"/> (the browser reloads).</summary>
    /// <param name="url">URL to redirect to.</param>
    /// <returns>This instance, for chaining.</returns>
    public HtmxResponse Redirect(string url) => Set(HtmxResponseHeaders.Redirect, url);

    /// <summary>Makes the browser reload the current page.</summary>
    /// <returns>This instance, for chaining.</returns>
    public HtmxResponse Refresh() => Set(HtmxResponseHeaders.Refresh, "true");

    /// <summary>Pushes <paramref name="url"/> onto browser history (adds a back-button entry).</summary>
    /// <param name="url">URL to show in the address bar.</param>
    /// <returns>This instance, for chaining.</returns>
    public HtmxResponse PushUrl(string url) => Set(HtmxResponseHeaders.PushUrl, url);

    /// <summary>Replaces the address bar URL without adding a history entry (ideal for search-as-you-type).</summary>
    /// <param name="url">URL to show in the address bar.</param>
    /// <returns>This instance, for chaining.</returns>
    public HtmxResponse ReplaceUrl(string url) => Set(HtmxResponseHeaders.ReplaceUrl, url);

    // ---- Swap overrides ---------------------------------------------------------------------

    /// <summary>Overrides <c>hx-swap</c> for this response, e.g. <c>"none"</c> or <c>"outerHTML"</c>.</summary>
    /// <param name="swap">Any valid hx-swap value.</param>
    /// <returns>This instance, for chaining.</returns>
    public HtmxResponse Reswap(string swap) => Set(HtmxResponseHeaders.Reswap, swap);

    /// <summary>Overrides <c>hx-target</c> for this response.</summary>
    /// <param name="selector">CSS selector of the element to swap into.</param>
    /// <returns>This instance, for chaining.</returns>
    public HtmxResponse Retarget(string selector) => Set(HtmxResponseHeaders.Retarget, selector);

    /// <summary>Overrides <c>hx-select</c>: only the part of the response matching <paramref name="selector"/> is swapped in.</summary>
    /// <param name="selector">CSS selector within the response.</param>
    /// <returns>This instance, for chaining.</returns>
    public HtmxResponse Reselect(string selector) => Set(HtmxResponseHeaders.Reselect, selector);

    // ---- Internals --------------------------------------------------------------------------

    /// <summary>Sets a single-valued header, replacing any previous value.</summary>
    private HtmxResponse Set(string header, string value)
    {
        _response.Headers[header] = value;
        return this;
    }

    /// <summary>
    /// Adds an event to the per-request dictionary for <paramref name="header"/> and rewrites the header
    /// with the full JSON, so earlier events on the same request are kept.
    /// </summary>
    private HtmxResponse AddTrigger(string header, string eventName, object? detail)
    {
        // State lives in HttpContext.Items (not this object) so separate Htmx() calls share it.
        var items = _response.HttpContext.Items;
        if (items[TriggersKey] is not Dictionary<string, Dictionary<string, object?>> all)
        {
            all = [];
            items[TriggersKey] = all;
        }

        if (!all.TryGetValue(header, out var events))
        {
            events = [];
            all[header] = events;
        }

        events[eventName] = detail;

        // The default (ASCII-safe) encoder escapes non-ASCII characters, so the header value is always valid.
        _response.Headers[header] = JsonSerializer.Serialize(events, JsonOptions);
        return this;
    }
}
