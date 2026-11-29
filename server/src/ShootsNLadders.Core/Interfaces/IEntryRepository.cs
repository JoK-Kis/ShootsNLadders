using ShootsNLadders.Core.Entities;

namespace ShootsNLadders.Core.Interfaces;

public interface IEntryRepository
{
    void Add(Entry entry);

    void Remove(Entry entry);

    Task<Entry?> GetByDateAsync(Guid userId, DateOnly date, CancellationToken ct = default);

    Task<IReadOnlyList<Entry>> GetRangeAsync(Guid userId, DateOnly? from, DateOnly? to, CancellationToken ct = default);
}
