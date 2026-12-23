namespace RazorX.Application.Common;

/// <summary>
/// One page of a larger result set, plus the numbers needed to render paging controls
/// (e.g. the "Load more (14 remaining)" button).
/// </summary>
/// <typeparam name="T">Item type.</typeparam>
/// <param name="Items">The items on this page.</param>
/// <param name="Page">1-based page number.</param>
/// <param name="PageSize">Maximum items per page.</param>
/// <param name="TotalCount">Total matching items across all pages.</param>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    /// <summary>True if there are more items after this page.</summary>
    public bool HasNextPage => Page * PageSize < TotalCount;

    /// <summary>How many items come after this page (never negative).</summary>
    public int Remaining => Math.Max(TotalCount - (Page * PageSize), 0);

    /// <summary>
    /// Projects the items to another type while keeping the paging numbers,
    /// e.g. <c>PagedResult&lt;Contact&gt;</c> to <c>PagedResult&lt;ContactDto&gt;</c>.
    /// </summary>
    /// <typeparam name="TOut">Target item type.</typeparam>
    /// <param name="map">Conversion applied to each item.</param>
    /// <returns>A new page with converted items.</returns>
    public PagedResult<TOut> Map<TOut>(Func<T, TOut> map) =>
        new(Items.Select(map).ToList(), Page, PageSize, TotalCount);
}
