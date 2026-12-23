using Microsoft.AspNetCore.WebUtilities;
using RazorX.Web.Features;

namespace RazorX.Web.Features.Contacts;

/// <summary>
/// Every URL the contacts feature uses, in one place.
/// </summary>
/// <remarks>
/// Components build their <c>href</c> and <c>hx-*</c> attributes from these instead of hard-coding
/// strings, and <see cref="ContactEndpoints"/> maps the matching routes. When you change a route,
/// change it here and in <c>ContactEndpoints.MapContactEndpoints</c>.
/// </remarks>
public static class ContactRoutes
{
    // ---- Full pages (Blazor @page routes) -------------------------------------------------------

    /// <summary>The contacts list page.</summary>
    public const string List = "/contacts";

    /// <summary>The list page with an optional search, e.g. <c>/contacts?q=ada</c>.</summary>
    /// <param name="query">Search text; null/blank gives the plain list URL.</param>
    public static string ListFor(string? query) =>
        string.IsNullOrWhiteSpace(query) ? List : QueryHelpers.AddQueryString(List, "q", query.Trim());

    /// <summary>A contact's details page.</summary>
    /// <param name="id">Contact id.</param>
    public static string Details(Guid id) => $"{List}/{id}";

    // ---- htmx fragments (minimal API endpoints under /hx) ---------------------------------------

    /// <summary>Base path for all contact fragments: <c>/hx/contacts</c>.</summary>
    public const string Fragments = FeatureEndpoints.HypermediaPrefix + "/contacts";

    /// <summary>GET: one page of table rows (search results).</summary>
    public const string Rows = Fragments + "/rows";

    /// <summary>GET: the contact-count badge.</summary>
    public const string Count = Fragments + "/count";

    /// <summary>GET: an empty create form (for the modal).</summary>
    public const string New = Fragments + "/new";

    /// <summary>POST: create a contact.</summary>
    public const string Create = Fragments;

    /// <summary>POST: validate the email field while typing.</summary>
    public const string ValidateEmail = Fragments + "/validate/email";

    /// <summary>GET: a specific page of rows for "Load more".</summary>
    /// <param name="query">Current search text, carried forward so page 2 matches page 1.</param>
    /// <param name="page">1-based page number.</param>
    public static string RowsPage(string? query, int page)
    {
        var parameters = new Dictionary<string, string?> { ["page"] = page.ToString() };
        if (!string.IsNullOrWhiteSpace(query))
        {
            parameters["q"] = query.Trim();
        }

        return QueryHelpers.AddQueryString(Rows, parameters);
    }

    /// <summary>GET: the details card (re-fetched after edits).</summary>
    /// <param name="id">Contact id.</param>
    public static string Card(Guid id) => $"{Fragments}/{id}/card";

    /// <summary>GET: the edit form, pre-filled (for the modal).</summary>
    /// <param name="id">Contact id.</param>
    public static string Edit(Guid id) => $"{Fragments}/{id}/edit";

    /// <summary>PUT: save the modal edit form.</summary>
    /// <param name="id">Contact id.</param>
    public static string Update(Guid id) => $"{Fragments}/{id}";

    /// <summary>GET: a read-only table row (also used to cancel inline editing).</summary>
    /// <param name="id">Contact id.</param>
    public static string Row(Guid id) => $"{Fragments}/{id}/row";

    /// <summary>GET: an editable table row (click-to-edit).</summary>
    /// <param name="id">Contact id.</param>
    public static string EditRow(Guid id) => $"{Fragments}/{id}/row/edit";

    /// <summary>PUT: save an inline-edited row.</summary>
    /// <param name="id">Contact id.</param>
    public static string UpdateRow(Guid id) => $"{Fragments}/{id}/row";

    /// <summary>PATCH: toggle the favorite star.</summary>
    /// <param name="id">Contact id.</param>
    public static string Favorite(Guid id) => $"{Fragments}/{id}/favorite";

    /// <summary>DELETE: delete a contact.</summary>
    /// <param name="id">Contact id.</param>
    /// <param name="navigateToList">
    /// True when deleting from the details page: the response then navigates back to the list
    /// (HX-Location) instead of removing a table row.
    /// </param>
    public static string Delete(Guid id, bool navigateToList = false) =>
        navigateToList ? $"{Fragments}/{id}?navigate=true" : $"{Fragments}/{id}";
}
