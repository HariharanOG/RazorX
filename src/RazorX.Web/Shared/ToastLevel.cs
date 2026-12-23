namespace RazorX.Web.Shared;

/// <summary>
/// Visual style of a toast. Sent to the browser in lower-case and mapped to a daisyUI alert class in
/// <c>site.js</c> (<c>alert-info</c>, <c>alert-success</c>, <c>alert-warning</c>, <c>alert-error</c>).
/// </summary>
public enum ToastLevel
{
    /// <summary>Neutral information (blue).</summary>
    Info,

    /// <summary>Something worked (green).</summary>
    Success,

    /// <summary>Something needs attention but nothing failed (amber).</summary>
    Warning,

    /// <summary>Something failed (red). Announced to screen readers as an alert.</summary>
    Error,
}
