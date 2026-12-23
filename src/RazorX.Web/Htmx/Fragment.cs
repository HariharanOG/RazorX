using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http.HttpResults;

namespace RazorX.Web.Htmx;

/// <summary>
/// Renders a Blazor component as a standalone HTML fragment (no layout, no &lt;html&gt;) from a minimal API endpoint.
/// </summary>
/// <remarks>
/// This is the heart of the template's approach: the same <c>.razor</c> components build full pages
/// (rendered by the router with a layout) and htmx partials (rendered by this helper).
/// </remarks>
/// <example>
/// <code>
/// group.MapGet("/{id:guid}/row", async (Guid id, IContactService contacts) =>
///     Fragment.Render&lt;ContactRow&gt;(new { Contact = await contacts.GetAsync(id) }));
/// </code>
/// </example>
public static class Fragment
{
    /// <summary>Creates an <see cref="IResult"/> that renders <typeparamref name="TComponent"/> to the response.</summary>
    /// <typeparam name="TComponent">The component to render.</typeparam>
    /// <param name="parameters">
    /// Anonymous object whose property names match the component's <c>[Parameter]</c> properties,
    /// e.g. <c>new { Contact = dto, Errors = result.Errors }</c>. Null for a component without parameters.
    /// </param>
    /// <param name="statusCode">Optional status code, e.g. 422 to return a form with validation errors. Defaults to 200.</param>
    /// <returns>A result the endpoint can return directly.</returns>
    public static RazorComponentResult<TComponent> Render<TComponent>(object? parameters = null, int? statusCode = null)
        where TComponent : IComponent
    {
        var result = parameters is null
            ? new RazorComponentResult<TComponent>()
            : new RazorComponentResult<TComponent>(parameters);

        result.StatusCode = statusCode;
        return result;
    }
}
