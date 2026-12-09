using ShootsNLadders.Core.Entities;
using ShootsNLadders.Core.Interfaces;

namespace ShootsNLadders.Core.Tests.Fakes;

public sealed class FakeEntryRepository : IEntryRepository
{
    public List<Entry> Entries { get; } = [];

    public void Add(Entry entry) => Entries.Add(entry);

    public void Remove(Entry entry) => Entries.Remove(entry);

    public Task<Entry?> GetByDateAsync(Guid userId, DateOnly date, CancellationToken ct = default)
        => Task.FromResult(Entries.FirstOrDefault(e => e.UserId == userId && e.Date == date));

    public Task<IReadOnlyList<Entry>> GetRangeAsync(Guid userId, DateOnly? from, DateOnly? to, CancellationToken ct = default)
    {
        IReadOnlyList<Entry> result = Entries
            .Where(e => e.UserId == userId)
            .Where(e => from is null || e.Date >= from)
            .Where(e => to is null || e.Date <= to)
            .OrderByDescending(e => e.Date)
            .ToList();

        return Task.FromResult(result);
    }
}
