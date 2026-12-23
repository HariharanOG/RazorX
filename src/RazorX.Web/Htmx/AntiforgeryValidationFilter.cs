using Microsoft.AspNetCore.Antiforgery;
using RazorX.Web.Shared;

namespace RazorX.Web.Htmx;

/// <summary>
/// Endpoint filter that rejects state-changing requests (POST, PUT, PATCH, DELETE) that lack a valid
/// antiforgery token, protecting against cross-site request forgery (CSRF).
/// </summary>
/// <remarks>
/// <para>
/// ASP.NET Core only validates automatically for endpoints that bind a form. Many htmx actions don't
/// (e.g. <c>hx-delete</c>, <c>hx-patch</c> without a body), so this filter covers all of them.
/// It is applied to the whole <c>/hx</c> group in <c>FeatureEndpoints</c>.
/// </para>
/// <para>
/// The browser sends the token as a <c>RequestVerificationToken</c> header on every htmx request,
/// because <c>App.razor</c> puts it in <c>hx-headers</c> on &lt;body&gt;.
/// </para>
/// </remarks>
/// <param name="antiforgery">ASP.NET Core antiforgery service.</param>
public sealed class AntiforgeryValidationFilter(IAntiforgery antiforgery) : IEndpointFilter
{
    /// <summary>Validates the token for unsafe methods, then calls the endpoint.</summary>
    /// <param name="context">The endpoint invocation (gives access to <see cref="HttpContext"/>).</param>
    /// <param name="next">The next filter or the endpoint itself.</param>
    /// <returns>400 Bad Request (with an error toast) when the token is missing or invalid; otherwise the endpoint's result.</returns>
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var method = http.Request.Method;

        // Safe methods must not change state, so they don't need a token.
        var isSafe = HttpMethods.IsGet(method) || HttpMethods.IsHead(method)
            || HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method);

        if (!isSafe && !await antiforgery.IsRequestValidAsync(http))
        {
            // Most likely cause in practice: the page was open so long the token cookie expired.
            http.Response.Htmx().Toast("Your session has expired. Please reload the page.", ToastLevel.Error);
            return Results.BadRequest();
        }

        return await next(context);
    }
}
