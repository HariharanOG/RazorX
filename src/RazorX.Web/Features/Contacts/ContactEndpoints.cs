using Microsoft.AspNetCore.Mvc;
using RazorX.Application.Common;
using RazorX.Application.Contacts;
using RazorX.Web.Components.Shared;
using RazorX.Web.Features.Contacts.Components;
using RazorX.Web.Htmx;
using RazorX.Web.Shared;

namespace RazorX.Web.Features.Contacts;

/// <summary>
/// htmx endpoints for the contacts feature (mapped under <c>/hx/contacts</c>).
/// </summary>
/// <remarks>
/// <para>Every handler follows the same shape:</para>
/// <list type="number">
///   <item>Call an <see cref="IContactService"/> use case.</item>
///   <item>Map the <see cref="Result{T}"/> to a response: a fragment (<see cref="Fragment.Render{TComponent}"/>),
///         204 No Content, or 404.</item>
///   <item>Optionally add htmx headers (events, toasts, URL changes) via <c>http.Response.Htmx()</c>.</item>
/// </list>
/// <para>Status code conventions (configured in <c>App.razor</c>):</para>
/// <list type="bullet">
///   <item><b>200</b> + HTML: swap it in.</item>
///   <item><b>204</b>: nothing to swap; only the headers matter (e.g. close modal + toast).</item>
///   <item><b>422</b> + HTML: validation failed; swap in the re-rendered form showing errors.</item>
///   <item><b>404</b>: not swapped; the toast explains what happened.</item>
/// </list>
/// </remarks>
public static class ContactEndpoints
{
    /// <summary>Rows per page in the contacts table (also used by <c>ContactsPage</c> for the first render).</summary>
    public const int PageSize = 10;

    /// <summary>Maps all contact fragment endpoints. URLs are built with <see cref="ContactRoutes"/>.</summary>
    /// <param name="hx">The <c>/hx</c> route group from <see cref="FeatureEndpoints"/>.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IEndpointRouteBuilder MapContactEndpoints(this IEndpointRouteBuilder hx)
    {
        var group = hx.MapGroup("/contacts");

        // Active search + "load more" pagination.
        group.MapGet("/rows", GetRows);
        group.MapGet("/count", GetCount);

        // Create in a modal, with inline email validation.
        group.MapGet("/new", NewForm);
        group.MapPost("", Create);
        group.MapPost("/validate/email", ValidateEmail);

        // Details card + edit in a modal.
        group.MapGet("/{id:guid}/card", GetCard);
        group.MapGet("/{id:guid}/edit", EditForm);
        group.MapPut("/{id:guid}", Update);

        // Click-to-edit table rows.
        group.MapGet("/{id:guid}/row", GetRow);
        group.MapGet("/{id:guid}/row/edit", EditRow);
        group.MapPut("/{id:guid}/row", UpdateRow);

        // Small actions.
        group.MapPatch("/{id:guid}/favorite", ToggleFavorite);
        group.MapDelete("/{id:guid}", Delete);

        return hx;
    }

    // =================================================================================================
    // Search and paging
    // =================================================================================================

    /// <summary>
    /// GET /hx/contacts/rows?q=&amp;page= → <see cref="ContactRows"/>.
    /// Used by the search box (page 1, swapped into the &lt;tbody&gt;) and "Load more" (page 2+, replaces the load-more row).
    /// </summary>
    /// <param name="q">Search text.</param>
    /// <param name="page">1-based page; defaults to 1.</param>
    /// <param name="contacts">Contact use cases.</param>
    /// <param name="http">Current request (for response headers).</param>
    /// <param name="ct">Request-aborted token.</param>
    private static async Task<IResult> GetRows(string? q, int? page, IContactService contacts, HttpContext http, CancellationToken ct)
    {
        var current = Math.Max(page ?? 1, 1);
        var result = await contacts.SearchAsync(q, current, PageSize, ct);

        // A new search (page 1) updates the address bar to /contacts?q=..., so refresh, share and back
        // all show the same results. Replace (not push) avoids a history entry per keystroke.
        if (current == 1)
        {
            http.Response.Htmx().ReplaceUrl(ContactRoutes.ListFor(q));
        }

        return Fragment.Render<ContactRows>(new { Result = result, Query = q });
    }

    /// <summary>GET /hx/contacts/count → <see cref="ContactCount"/>. Re-fetched by the badge when contacts change.</summary>
    /// <param name="contacts">Contact use cases.</param>
    /// <param name="ct">Request-aborted token.</param>
    private static async Task<IResult> GetCount(IContactService contacts, CancellationToken ct) =>
        Fragment.Render<ContactCount>(new { Count = await contacts.CountAsync(ct) });

    // =================================================================================================
    // Create (modal)
    // =================================================================================================

    /// <summary>GET /hx/contacts/new → empty <see cref="ContactForm"/>, swapped into <c>#modal-content</c> (site.js opens the dialog).</summary>
    private static IResult NewForm() => Fragment.Render<ContactForm>(new { Input = new ContactInput() });

    /// <summary>
    /// POST /hx/contacts. Invalid → 422 + form with errors. Valid → 204 + events: refresh lists,
    /// close the modal, show a toast.
    /// </summary>
    /// <param name="input">Form fields bound by name.</param>
    /// <param name="contacts">Contact use cases.</param>
    /// <param name="http">Current request (for response headers).</param>
    /// <param name="ct">Request-aborted token.</param>
    private static async Task<IResult> Create([FromForm] ContactInput input, IContactService contacts, HttpContext http, CancellationToken ct)
    {
        var result = await contacts.CreateAsync(input, ct);
        if (!result.IsSuccess)
        {
            // Same form, user's values preserved, errors shown next to each field.
            return Fragment.Render<ContactForm>(new { Input = input, result.Errors }, StatusCodes.Status422UnprocessableEntity);
        }

        http.Response.Htmx()
            .Trigger(ContactEvents.Changed)
            .CloseModal()
            .Toast($"{result.Value.FullName} was added.", ToastLevel.Success);

        return Results.NoContent();
    }

    /// <summary>
    /// POST /hx/contacts/validate/email → <see cref="FieldFeedback"/> for the Email field only.
    /// Fired while typing; htmx swaps just the message under the input so focus is never lost.
    /// </summary>
    /// <param name="email">Email as typed.</param>
    /// <param name="id">Hidden form field present when editing, so the contact's own email isn't flagged as a duplicate.</param>
    /// <param name="contacts">Contact use cases.</param>
    /// <param name="ct">Request-aborted token.</param>
    private static async Task<IResult> ValidateEmail([FromForm] string? email, [FromForm] Guid? id, IContactService contacts, CancellationToken ct)
    {
        var error = await contacts.ValidateEmailAsync(email, id, ct);
        return Fragment.Render<FieldFeedback>(new { Field = nameof(ContactInput.Email), Message = error });
    }

    // =================================================================================================
    // Details card + edit (modal)
    // =================================================================================================

    /// <summary>GET /hx/contacts/{id}/card → <see cref="ContactCard"/>. Re-fetched by the card itself after edits.</summary>
    /// <param name="id">Contact id.</param>
    /// <param name="contacts">Contact use cases.</param>
    /// <param name="http">Current request (for the not-found toast).</param>
    /// <param name="ct">Request-aborted token.</param>
    private static async Task<IResult> GetCard(Guid id, IContactService contacts, HttpContext http, CancellationToken ct)
    {
        var contact = await contacts.GetAsync(id, ct);
        return contact is null ? NotFound(http) : Fragment.Render<ContactCard>(new { Contact = contact });
    }

    /// <summary>GET /hx/contacts/{id}/edit → pre-filled <see cref="ContactForm"/> for the modal.</summary>
    /// <param name="id">Contact id.</param>
    /// <param name="contacts">Contact use cases.</param>
    /// <param name="http">Current request (for the not-found toast).</param>
    /// <param name="ct">Request-aborted token.</param>
    private static async Task<IResult> EditForm(Guid id, IContactService contacts, HttpContext http, CancellationToken ct)
    {
        var contact = await contacts.GetAsync(id, ct);
        return contact is null
            ? NotFound(http)
            : Fragment.Render<ContactForm>(new { Input = contact.ToInput(), ContactId = (Guid?)id });
    }

    /// <summary>
    /// PUT /hx/contacts/{id} (modal edit). Invalid → 422 + form. Valid → 204 + events: the card and
    /// lists refresh, the modal closes, a toast shows.
    /// </summary>
    /// <param name="id">Contact id.</param>
    /// <param name="input">Form fields bound by name.</param>
    /// <param name="contacts">Contact use cases.</param>
    /// <param name="http">Current request (for response headers).</param>
    /// <param name="ct">Request-aborted token.</param>
    private static async Task<IResult> Update(Guid id, [FromForm] ContactInput input, IContactService contacts, HttpContext http, CancellationToken ct)
    {
        var result = await contacts.UpdateAsync(id, input, ct);
        switch (result.Status)
        {
            case ResultStatus.NotFound:
                return NotFound(http);
            case ResultStatus.Invalid:
                return Fragment.Render<ContactForm>(
                    new { Input = input, result.Errors, ContactId = (Guid?)id },
                    StatusCodes.Status422UnprocessableEntity);
        }

        http.Response.Htmx()
            .Trigger(ContactEvents.Changed)
            .CloseModal()
            .Toast($"{result.Value!.FullName} was updated.", ToastLevel.Success);

        return Results.NoContent();
    }

    // =================================================================================================
    // Click-to-edit rows
    // =================================================================================================

    /// <summary>GET /hx/contacts/{id}/row → read-only <see cref="ContactRow"/> (used by the inline editor's Cancel button).</summary>
    /// <param name="id">Contact id.</param>
    /// <param name="contacts">Contact use cases.</param>
    /// <param name="http">Current request (for the not-found toast).</param>
    /// <param name="ct">Request-aborted token.</param>
    private static async Task<IResult> GetRow(Guid id, IContactService contacts, HttpContext http, CancellationToken ct)
    {
        var contact = await contacts.GetAsync(id, ct);
        return contact is null ? NotFound(http) : Fragment.Render<ContactRow>(new { Contact = contact });
    }

    /// <summary>GET /hx/contacts/{id}/row/edit → <see cref="ContactEditRow"/>, which replaces the read-only row.</summary>
    /// <param name="id">Contact id.</param>
    /// <param name="contacts">Contact use cases.</param>
    /// <param name="http">Current request (for the not-found toast).</param>
    /// <param name="ct">Request-aborted token.</param>
    private static async Task<IResult> EditRow(Guid id, IContactService contacts, HttpContext http, CancellationToken ct)
    {
        var contact = await contacts.GetAsync(id, ct);
        return contact is null
            ? NotFound(http)
            : Fragment.Render<ContactEditRow>(new { ContactId = id, Input = contact.ToInput() });
    }

    /// <summary>
    /// PUT /hx/contacts/{id}/row (inline edit). Invalid → 422 + the edit row with errors.
    /// Valid → 200 + the read-only row (swapped in place) + a toast.
    /// </summary>
    /// <param name="id">Contact id.</param>
    /// <param name="input">Values from the row's inputs (hx-include="closest tr").</param>
    /// <param name="contacts">Contact use cases.</param>
    /// <param name="http">Current request (for response headers).</param>
    /// <param name="ct">Request-aborted token.</param>
    private static async Task<IResult> UpdateRow(Guid id, [FromForm] ContactInput input, IContactService contacts, HttpContext http, CancellationToken ct)
    {
        var result = await contacts.UpdateAsync(id, input, ct);
        switch (result.Status)
        {
            case ResultStatus.NotFound:
                return NotFound(http);
            case ResultStatus.Invalid:
                return Fragment.Render<ContactEditRow>(
                    new { ContactId = id, Input = input, result.Errors },
                    StatusCodes.Status422UnprocessableEntity);
        }

        http.Response.Htmx().Toast($"{result.Value!.FullName} was updated.", ToastLevel.Success);
        return Fragment.Render<ContactRow>(new { Contact = result.Value });
    }

    // =================================================================================================
    // Small actions
    // =================================================================================================

    /// <summary>PATCH /hx/contacts/{id}/favorite → the re-rendered <see cref="FavoriteButton"/> only.</summary>
    /// <param name="id">Contact id.</param>
    /// <param name="contacts">Contact use cases.</param>
    /// <param name="http">Current request (for the not-found toast).</param>
    /// <param name="ct">Request-aborted token.</param>
    private static async Task<IResult> ToggleFavorite(Guid id, IContactService contacts, HttpContext http, CancellationToken ct)
    {
        var result = await contacts.ToggleFavoriteAsync(id, ct);
        return result.IsSuccess
            ? Fragment.Render<FavoriteButton>(new { ContactId = id, result.Value.IsFavorite })
            : NotFound(http);
    }

    /// <summary>
    /// DELETE /hx/contacts/{id}[?navigate=true].
    /// From the table: empty 200, so the row is swapped for nothing (after a fade-out), plus a count refresh.
    /// From the details page (<paramref name="navigate"/>): 204 + HX-Location back to the list.
    /// </summary>
    /// <param name="id">Contact id.</param>
    /// <param name="navigate">True when called from the details page.</param>
    /// <param name="contacts">Contact use cases.</param>
    /// <param name="http">Current request (for response headers).</param>
    /// <param name="ct">Request-aborted token.</param>
    private static async Task<IResult> Delete(Guid id, bool? navigate, IContactService contacts, HttpContext http, CancellationToken ct)
    {
        var result = await contacts.DeleteAsync(id, ct);
        if (!result.IsSuccess)
        {
            return NotFound(http);
        }

        var htmx = http.Response.Htmx().Toast($"{result.Value.FullName} was deleted.");

        if (navigate == true)
        {
            // Navigate like a boosted link. The toast container has hx-preserve, so the toast survives.
            htmx.Location(ContactRoutes.List);
            return Results.NoContent();
        }

        // An empty 200 (not 204) is required here: htmx doesn't swap 204s, and we want the row replaced with nothing.
        htmx.Trigger(ContactEvents.CountChanged);
        return Results.Ok();
    }

    // =================================================================================================
    // Helpers
    // =================================================================================================

    /// <summary>Bare 404 with a warning toast. htmx won't swap it, so the page stays as it was.</summary>
    /// <param name="http">Current request (for response headers).</param>
    private static IResult NotFound(HttpContext http)
    {
        http.Response.Htmx().Toast("That contact no longer exists.", ToastLevel.Warning);
        return Results.NotFound();
    }
}
