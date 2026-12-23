namespace RazorX.Web.Shared;

/// <summary>
/// Names of app-wide client events raised via <c>HX-Trigger</c>. <c>wwwroot/js/site.js</c> listens for these.
/// </summary>
/// <remarks>
/// Raise them with the helpers in <see cref="HtmxResponseAppExtensions"/> rather than by name.
/// Feature-specific events live with their feature (e.g. <c>ContactEvents</c>).
/// If you rename one, rename it in <c>site.js</c> too.
/// </remarks>
public static class AppEvents
{
    /// <summary>Shows a daisyUI toast. Detail: <c>{ message, level }</c> where level is info | success | warning | error.</summary>
    public const string ShowToast = "showToast";

    /// <summary>Closes the shared <c>&lt;dialog id="modal"&gt;</c> defined in <c>MainLayout.razor</c>.</summary>
    public const string CloseModal = "closeModal";
}
