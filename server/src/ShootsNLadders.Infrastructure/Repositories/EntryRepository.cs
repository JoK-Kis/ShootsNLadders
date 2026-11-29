using Microsoft.EntityFrameworkCore;
using ShootsNLadders.Core.Entities;
using ShootsNLadders.Core.Interfaces;
using ShootsNLadders.Infrastructure.Data;

namespace ShootsNLadders.Infrastructure.Repositories;

public sealed class EntryRepository(AppDbContext db) : IEntryRepository
{
    public void Add(Entry entry) => db.Entries.Add(entry);

    public void Remove(Entry entry) => db.Entries.Remove(entry);

    public Task<Entry?> GetByDateAsync(DateOnly date, CancellationToken ct = default)
        => db.Entries.FirstOrDefaultAsync(e => e.Date == date, ct);

    public async Task<IReadOnlyList<Entry>> GetAllAsync(CancellationToken ct = default)
        => await db.Entries
            .AsNoTracking()
            .OrderByDescending(e => e.Date)
            .ToListAsync(ct);
}
