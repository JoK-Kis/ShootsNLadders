using System.Buffers.Text;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShootsNLadders.Core.Common;
using ShootsNLadders.Core.Errors;
using ShootsNLadders.Core.Interfaces;
using ShootsNLadders.Core.Services.Inputs;
using ShootsNLadders.Core.Services.Outputs;
using ShootsNLadders.Infrastructure.Data;

namespace ShootsNLadders.Infrastructure.Identity;

public sealed class AuthService(
    UserManager<AppUser> users,
    AppDbContext db,
    AccessTokenGenerator accessTokens,
    IOptions<JwtOptions> options,
    TimeProvider time) : IAuthService
{
    private const int SecretLength = 32;

    public async Task<Result<AuthTokens>> RegisterAsync(RegisterInput input, CancellationToken ct = default)
    {
        var codeHash = InviteCodes.Hash(input.InviteCode);
        var invite = await db.Invites.FirstOrDefaultAsync(i => i.CodeHash == codeHash, ct);
        if (invite is null || invite.UsedAt is not null)
            return Result<AuthTokens>.Failure(AuthErrors.InvalidInvite);

        var now = time.GetUtcNow().UtcDateTime;
        var user = new AppUser { Id = Guid.NewGuid(), UserName = input.UserName };
        invite.UsedAt = now;
        invite.UsedByUserId = user.Id;

        // CreateAsync saves the context, so the invite change above is saved in the same transaction.
        IdentityResult created;
        try
        {
            created = await users.CreateAsync(user, input.Password);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<AuthTokens>.Failure(AuthErrors.InvalidInvite);
        }
        catch (UniqueConstraintException)
        {
            return Result<AuthTokens>.Failure(AuthErrors.UserNameTaken);
        }

        if (!created.Succeeded)
            return Result<AuthTokens>.Failure(ToError(created.Errors));

        return Result<AuthTokens>.Success(await StartSessionAsync(user, now, ct));
    }

    public async Task<Result<AuthTokens>> LoginAsync(LoginInput input, CancellationToken ct = default)
    {
        var user = await users.FindByNameAsync(input.UserName);
        if (user is null || !await users.CheckPasswordAsync(user, input.Password))
            return Result<AuthTokens>.Failure(AuthErrors.InvalidCredentials);

        return Result<AuthTokens>.Success(await StartSessionAsync(user, time.GetUtcNow().UtcDateTime, ct));
    }

    public async Task<Result<AuthTokens>> RefreshAsync(string refreshToken, CancellationToken ct = default)
    {
        if (!TryParse(refreshToken, out var sessionId, out var secret))
            return Result<AuthTokens>.Failure(AuthErrors.InvalidRefreshToken);

        var now = time.GetUtcNow().UtcDateTime;
        var session = await db.UserSessions.FirstOrDefaultAsync(s => s.Id == sessionId, ct);
        if (session is null || session.RevokedAt is not null || session.ExpiresAt <= now)
            return Result<AuthTokens>.Failure(AuthErrors.InvalidRefreshToken);

        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(secret), session.SecretHash))
        {
            // A rotated-away secret was sent again: likely stolen, so end the whole session.
            session.RevokedAt = now;
            await db.SaveChangesAsync(ct);
            return Result<AuthTokens>.Failure(AuthErrors.InvalidRefreshToken);
        }

        var user = await users.FindByIdAsync(session.UserId.ToString());
        if (user is null)
            return Result<AuthTokens>.Failure(AuthErrors.InvalidRefreshToken);

        var newSecret = RandomNumberGenerator.GetBytes(SecretLength);
        session.SecretHash = SHA256.HashData(newSecret);
        session.ExpiresAt = now.AddDays(options.Value.RefreshTokenDays);
        await db.SaveChangesAsync(ct);

        return Result<AuthTokens>.Success(await CreateTokensAsync(user, session, newSecret));
    }

    public async Task<Result> LogoutAsync(string refreshToken, CancellationToken ct = default)
    {
        if (!TryParse(refreshToken, out var sessionId, out var secret))
            return Result.Success();

        var session = await db.UserSessions.FirstOrDefaultAsync(s => s.Id == sessionId, ct);
        if (session is { RevokedAt: null }
            && CryptographicOperations.FixedTimeEquals(SHA256.HashData(secret), session.SecretHash))
        {
            session.RevokedAt = time.GetUtcNow().UtcDateTime;
            await db.SaveChangesAsync(ct);
        }

        return Result.Success();
    }

    private async Task<AuthTokens> StartSessionAsync(AppUser user, DateTime now, CancellationToken ct)
    {
        var secret = RandomNumberGenerator.GetBytes(SecretLength);
        var session = new UserSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SecretHash = SHA256.HashData(secret),
            CreatedAt = now,
            ExpiresAt = now.AddDays(options.Value.RefreshTokenDays),
        };

        db.UserSessions.Add(session);
        await db.SaveChangesAsync(ct);

        return await CreateTokensAsync(user, session, secret);
    }

    private static Error ToError(IEnumerable<IdentityError> errors)
    {
        var list = errors.ToList();
        if (list.Any(e => e.Code == nameof(IdentityErrorDescriber.DuplicateUserName)))
            return AuthErrors.UserNameTaken;

        var passwordErrors = list.Where(e => e.Code.StartsWith("Password")).ToList();
        return passwordErrors.Count > 0
            ? AuthErrors.WeakPassword(string.Join(" ", passwordErrors.Select(e => e.Description)))
            : AuthErrors.InvalidUserName(string.Join(" ", list.Select(e => e.Description)));
    }

    private async Task<AuthTokens> CreateTokensAsync(AppUser user, UserSession session, byte[] secret)
    {
        var roles = await users.GetRolesAsync(user);
        var (accessToken, accessExpiresAt) = accessTokens.Create(user, roles);
        var refreshToken = $"{session.Id:N}.{Base64Url.EncodeToString(secret)}";

        return new AuthTokens(accessToken, accessExpiresAt, refreshToken, session.ExpiresAt);
    }

    private static bool TryParse(string refreshToken, out Guid sessionId, out byte[] secret)
    {
        sessionId = Guid.Empty;
        secret = [];

        var parts = refreshToken.Split('.');
        if (parts.Length != 2 || !Guid.TryParseExact(parts[0], "N", out sessionId) || !Base64Url.IsValid(parts[1]))
            return false;

        secret = Base64Url.DecodeFromChars(parts[1]);
        return secret.Length == SecretLength;
    }
}
