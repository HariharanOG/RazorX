namespace RazorX.Web.Features.Contacts;

/// <summary>
/// Names of client events the contacts feature raises via <c>HX-Trigger</c> after data changes.
/// </summary>
/// <remarks>
/// <para>
/// This is the "event-driven refresh" pattern. Components that show contact data subscribe with
/// <c>hx-trigger="contactsChanged from:body"</c> and re-fetch themselves. Endpoints just announce
/// <em>what happened</em> and never need to know which parts of which page are on screen.
/// </para>
/// <para>Subscribers: <c>ContactsPage</c> (table body), <c>ContactCount</c>, <c>ContactCard</c>.</para>
/// </remarks>
public static class ContactEvents
{
    /// <summary>A contact was created or edited: lists, counts and cards refresh.</summary>
    public const string Changed = "contactsChanged";

    /// <summary>The number of contacts changed without the list needing a reload (e.g. a row deleted in place).</summary>
    public const string CountChanged = "contactCountChanged";
}
