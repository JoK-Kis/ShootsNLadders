using ShootsNLadders.Core.Common;
using ShootsNLadders.Core.Services.Inputs;
using ShootsNLadders.Core.Services.Outputs;

namespace ShootsNLadders.Core.Interfaces;

public interface IAuthService
{
    Task<Result<Registration>> RegisterAsync(RegisterInput input, CancellationToken ct = default);

    Task<Result<AuthTokens>> LoginAsync(LoginInput input, CancellationToken ct = default);

    Task<Result<AuthTokens>> RefreshAsync(string refreshToken, CancellationToken ct = default);

    Task<Result> LogoutAsync(string refreshToken, CancellationToken ct = default);

    Task<Result<AuthTokens>> ResetPasswordAsync(ResetPasswordInput input, CancellationToken ct = default);

    Task<Result<IReadOnlyList<string>>> RegenerateRecoveryCodesAsync(Guid userId, string password, CancellationToken ct = default);

    Task<Result<IssuedResetCode>> IssueResetCodeAsync(string userName, CancellationToken ct = default);
}
