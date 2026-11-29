using Microsoft.EntityFrameworkCore;
using ShootsNLadders.Core.Entities;
using ShootsNLadders.Core.Interfaces;
using ShootsNLadders.Infrastructure.Data;

namespace ShootsNLadders.Infrastructure.Repositories;

public sealed class EntryRepository(AppDbContext db) : IEntryRepository
{
    public void Add(Entry entry) => db.Entries.Add(entry);

    public void Remove(Entry entry) => db.Entries.Remove(entry);

    public Task<Entry?> GetByDateAsync(Guid userId, DateOnly date, CancellationToken ct = default)
        => db.Entries.FirstOrDefaultAsync(e => e.UserId == userId && e.Date == date, ct);

    public async Task<IReadOnlyList<Entry>> GetRangeAsync(Guid userId, DateOnly? from, DateOnly? to, CancellationToken ct = default)
    {
        var query = db.Entries.AsNoTracking().Where(e => e.UserId == userId);

        if (from is not null)
            query = query.Where(e => e.Date >= from);
        if (to is not null)
            query = query.Where(e => e.Date <= to);

        return await query.OrderByDescending(e => e.Date).ToListAsync(ct);
    }
}
