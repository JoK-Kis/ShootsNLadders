using ShootsNLadders.Core.Common;
using ShootsNLadders.Core.Services.Outputs;

namespace ShootsNLadders.Core.Interfaces;

public interface IInviteService
{
    Task<CreatedInvite> CreateAsync(CancellationToken ct = default);

    Task<IReadOnlyList<InviteSummary>> ListAsync(CancellationToken ct = default);

    Task<Result> RevokeAsync(Guid id, CancellationToken ct = default);
}
