using ShootsNLadders.Core.Common;
using ShootsNLadders.Core.Entities;
using ShootsNLadders.Core.Services.Inputs;

namespace ShootsNLadders.Core.Interfaces;

public interface IEntryService
{
    Task<Result<Entry>> CreateAsync(CreateEntryInput input, CancellationToken ct = default);

    Task<Result<IReadOnlyList<Entry>>> GetRangeAsync(DateOnly? from, DateOnly? to, CancellationToken ct = default);

    Task<Result<Entry>> GetByDateAsync(DateOnly date, CancellationToken ct = default);

    Task<Result<Entry>> UpdateAsync(DateOnly date, UpdateEntryInput input, CancellationToken ct = default);

    Task<Result> DeleteAsync(DateOnly date, CancellationToken ct = default);
}
