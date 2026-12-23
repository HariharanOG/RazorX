using Microsoft.EntityFrameworkCore;
using RazorX.Application.Common;
using RazorX.Application.Contacts;
using RazorX.Domain.Contacts;

namespace RazorX.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IContactRepository"/>.
/// </summary>
/// <remarks>
/// Queries are written once and work on SQLite, SQL Server and PostgreSQL. Changes are only staged
/// here; <c>IUnitOfWork.SaveChangesAsync</c> (the same <see cref="AppDbContext"/>) commits them.
/// </remarks>
/// <param name="db">The request's DbContext.</param>
public sealed class ContactRepository(AppDbContext db) : IContactRepository
{
    /// <inheritdoc />
    /// <remarks>Tracked query: modify the returned entity and save to update it.</remarks>
    public Task<Contact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Contacts.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    /// <inheritdoc />
    /// <remarks>Read-only (AsNoTracking) for speed, since search results are never modified.</remarks>
    public async Task<PagedResult<Contact>> SearchAsync(string? term, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = db.Contacts.AsNoTracking();

        // ---- Filter -------------------------------------------------------------------------
        if (!string.IsNullOrWhiteSpace(term))
        {
            // ToLower() keeps the search case-insensitive on every provider (PostgreSQL LIKE is case-sensitive).
            // Email needs no ToLower(): it's stored normalized to lower-case.
            var t = term.Trim().ToLowerInvariant();
            query = query.Where(c =>
                (c.FirstName + " " + c.LastName).ToLower().Contains(t)
                || c.Email.Contains(t)
                || (c.Company != null && c.Company.ToLower().Contains(t)));
        }

        // ---- Count + page -------------------------------------------------------------------
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(c => c.IsFavorite)
            .ThenBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Contact>(items, page, pageSize, total);
    }

    /// <inheritdoc />
    public Task<int> CountAsync(CancellationToken cancellationToken = default) => db.Contacts.CountAsync(cancellationToken);

    /// <inheritdoc />
    public Task<bool> EmailExistsAsync(string normalizedEmail, Guid? excludeId, CancellationToken cancellationToken = default) =>
        db.Contacts.AnyAsync(c => c.Email == normalizedEmail && (excludeId == null || c.Id != excludeId), cancellationToken);

    /// <inheritdoc />
    public void Add(Contact contact) => db.Contacts.Add(contact);

    /// <inheritdoc />
    public void Remove(Contact contact) => db.Contacts.Remove(contact);
}
