using ShootsNLadders.Core.Common;
using ShootsNLadders.Core.Services.Inputs;
using ShootsNLadders.Core.Services.Outputs;

namespace ShootsNLadders.Core.Interfaces;

public interface IAuthService
{
    Task<Result<AuthTokens>> RegisterAsync(RegisterInput input, CancellationToken ct = default);

    Task<Result<AuthTokens>> LoginAsync(LoginInput input, CancellationToken ct = default);

    Task<Result<AuthTokens>> RefreshAsync(string refreshToken, CancellationToken ct = default);

    Task<Result> LogoutAsync(string refreshToken, CancellationToken ct = default);
}
