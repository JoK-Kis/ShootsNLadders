using ShootsNLadders.Core.Common;
using ShootsNLadders.Core.Entities;
using ShootsNLadders.Core.Services.Inputs;

namespace ShootsNLadders.Core.Interfaces;

public interface IEntryService
{
    Task<Result<Entry>> CreateAsync(Guid userId, CreateEntryInput input, CancellationToken ct = default);

    Task<Result<IReadOnlyList<Entry>>> GetRangeAsync(Guid userId, DateOnly? from, DateOnly? to, CancellationToken ct = default);

    Task<Result<Entry>> GetByDateAsync(Guid userId, DateOnly date, CancellationToken ct = default);

    Task<Result<Entry>> UpdateAsync(Guid userId, DateOnly date, UpdateEntryInput input, CancellationToken ct = default);

    Task<Result> DeleteAsync(Guid userId, DateOnly date, CancellationToken ct = default);
}
