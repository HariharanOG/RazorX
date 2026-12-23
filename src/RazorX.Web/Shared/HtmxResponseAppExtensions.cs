using RazorX.Web.Htmx;

namespace RazorX.Web.Shared;

/// <summary>
/// App-specific conventions built on top of the generic <see cref="HtmxResponse"/> helpers.
/// </summary>
/// <remarks>
/// The <c>Htmx/</c> folder is reusable plumbing that knows nothing about this app's UI. This class is
/// where the app's own UI conventions (toasts, the shared modal) are expressed as server-side calls.
/// </remarks>
public static class HtmxResponseAppExtensions
{
    /// <summary>Shows a toast notification in the browser after this response.</summary>
    /// <param name="htmx">The response writer.</param>
    /// <param name="message">Text to show (plain text, not HTML).</param>
    /// <param name="level">Visual style. Defaults to <see cref="ToastLevel.Info"/>.</param>
    /// <returns>The same writer, for chaining.</returns>
    public static HtmxResponse Toast(this HtmxResponse htmx, string message, ToastLevel level = ToastLevel.Info) =>
        htmx.Trigger(AppEvents.ShowToast, new { message, level = level.ToString().ToLowerInvariant() });

    /// <summary>Closes the shared modal dialog (e.g. after a modal form saved successfully).</summary>
    /// <param name="htmx">The response writer.</param>
    /// <returns>The same writer, for chaining.</returns>
    public static HtmxResponse CloseModal(this HtmxResponse htmx) => htmx.Trigger(AppEvents.CloseModal);
}
