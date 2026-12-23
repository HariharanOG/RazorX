using RazorX.Web.Features.Contacts;
using RazorX.Web.Htmx;

namespace RazorX.Web.Features;

/// <summary>
/// Registers the htmx fragment endpoints of every feature under one route group.
/// </summary>
/// <remarks>
/// <para>URL convention:</para>
/// <list type="bullet">
///   <item><b>Pages</b> are Blazor <c>@page</c> routes, e.g. <c>/contacts</c>, <c>/contacts/{id}</c>.</item>
///   <item><b>Fragments</b> live under <see cref="HypermediaPrefix"/>, e.g. <c>/hx/contacts/rows</c>.</item>
/// </list>
/// <para>
/// Keeping them apart avoids route clashes (Blazor page endpoints accept both GET and POST) and makes
/// it obvious from a URL whether it returns a page or a partial.
/// </para>
/// </remarks>
public static class FeatureEndpoints
{
    /// <summary>Route prefix for endpoints that return htmx fragments.</summary>
    public const string HypermediaPrefix = "/hx";

    /// <summary>
    /// Creates the <c>/hx</c> group (with antiforgery protection) and maps each feature into it.
    /// Add one line here per new feature.
    /// </summary>
    /// <param name="app">The app's endpoint route builder.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IEndpointRouteBuilder MapFeatureEndpoints(this IEndpointRouteBuilder app)
    {
        var hx = app.MapGroup(HypermediaPrefix)
            .AddEndpointFilter<AntiforgeryValidationFilter>() // every unsafe /hx request needs a token
            .ExcludeFromDescription();                        // fragments aren't a public API (no OpenAPI)

        hx.MapContactEndpoints();

        return app;
    }
}
