using RazorX.Application.Abstractions;
using RazorX.Application.Common;
using RazorX.Application.Contacts;
using RazorX.Domain.Contacts;

namespace RazorX.Application.Tests.Fakes;

/// <summary>
/// Hand-rolled in-memory fake that implements both <see cref="IContactRepository"/> and
/// <see cref="IUnitOfWork"/>, so Application tests run without EF Core or a database.
/// </summary>
/// <remarks>
/// It mimics the real unit-of-work semantics: <see cref="Add"/> only stages an entity, and it becomes
/// visible in <see cref="Contacts"/> after <see cref="SaveChangesAsync"/>. Tests can therefore assert
/// that a use case actually committed its work.
/// </remarks>
public sealed class InMemoryContactRepository : IContactRepository, IUnitOfWork
{
    /// <summary>Entities added but not yet "saved".</summary>
    private readonly List<Contact> _pending = [];

    /// <summary>The "database". Tests may also seed it directly.</summary>
    public List<Contact> Contacts { get; } = [];

    /// <summary>How many times <see cref="SaveChangesAsync"/> was called.</summary>
    public int SaveCount { get; private set; }

    /// <inheritdoc />
    public Task<Contact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Contacts.FirstOrDefault(c => c.Id == id));

    /// <inheritdoc />
    /// <remarks>Simplified: matches the full name only, ordered by last name.</remarks>
    public Task<PagedResult<Contact>> SearchAsync(string? term, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = Contacts.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(c => c.FullName.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var all = query.OrderBy(c => c.LastName).ToList();
        var items = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return Task.FromResult(new PagedResult<Contact>(items, page, pageSize, all.Count));
    }

    /// <inheritdoc />
    public Task<int> CountAsync(CancellationToken cancellationToken = default) => Task.FromResult(Contacts.Count);

    /// <inheritdoc />
    public Task<bool> EmailExistsAsync(string normalizedEmail, Guid? excludeId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Contacts.Any(c => c.Email == normalizedEmail && c.Id != excludeId));

    /// <inheritdoc />
    public void Add(Contact contact) => _pending.Add(contact);

    /// <inheritdoc />
    /// <remarks>Removes immediately (simplification; the real repository stages deletes too).</remarks>
    public void Remove(Contact contact) => Contacts.Remove(contact);

    /// <summary>Moves staged additions into <see cref="Contacts"/> and counts the call.</summary>
    /// <param name="cancellationToken">Ignored.</param>
    /// <returns>Always 1.</returns>
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        Contacts.AddRange(_pending);
        _pending.Clear();
        SaveCount++;
        return Task.FromResult(1);
    }
}
