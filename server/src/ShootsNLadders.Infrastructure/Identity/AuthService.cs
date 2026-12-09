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
    private const int RecoveryCodeCount = 8;
    private static readonly TimeSpan AdminResetCodeLifetime = TimeSpan.FromHours(24);

    public async Task<Result<Registration>> RegisterAsync(RegisterInput input, CancellationToken ct = default)
    {
        var codeHash = OneTimeCodes.Hash(input.InviteCode);
        var invite = await db.Invites.FirstOrDefaultAsync(i => i.CodeHash == codeHash, ct);
        if (invite is null || invite.UsedAt is not null)
            return Result<Registration>.Failure(AuthErrors.InvalidInvite);

        if (!TimeZoneInfo.TryFindSystemTimeZoneById(input.TimeZone, out _))
            return Result<Registration>.Failure(UserErrors.InvalidTimeZone);

        var now = time.GetUtcNow().UtcDateTime;
        var user = new AppUser { Id = Guid.NewGuid(), UserName = input.UserName, TimeZoneId = input.TimeZone };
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
            return Result<Registration>.Failure(AuthErrors.InvalidInvite);
        }
        catch (UniqueConstraintException)
        {
            return Result<Registration>.Failure(AuthErrors.UserNameTaken);
        }

        if (!created.Succeeded)
            return Result<Registration>.Failure(ToError(created.Errors));

        var recoveryCodes = AddRecoveryCodes(user.Id, now, RecoveryCodeCount, expiresAt: null);
        var tokens = await StartSessionAsync(user, now, ct);
        return Result<Registration>.Success(new Registration(tokens, recoveryCodes));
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

    public async Task<Result<AuthTokens>> ResetPasswordAsync(ResetPasswordInput input, CancellationToken ct = default)
    {
        var user = await users.FindByNameAsync(input.UserName);
        if (user is null)
            return Result<AuthTokens>.Failure(AuthErrors.InvalidRecoveryCode);

        var now = time.GetUtcNow().UtcDateTime;
        var codeHash = OneTimeCodes.Hash(input.RecoveryCode);
        var code = await db.RecoveryCodes.FirstOrDefaultAsync(
            c => c.UserId == user.Id && c.CodeHash == codeHash && (c.ExpiresAt == null || c.ExpiresAt > now), ct);
        if (code is null)
            return Result<AuthTokens>.Failure(AuthErrors.InvalidRecoveryCode);

        var passwordError = await ValidatePasswordAsync(user, input.NewPassword);
        if (passwordError is not null)
            return Result<AuthTokens>.Failure(passwordError);

        db.RecoveryCodes.Remove(code);
        await RevokeAllSessionsAsync(user.Id, now, ct);
        user.PasswordHash = users.PasswordHasher.HashPassword(user, input.NewPassword);

        // Saves the password, the used code and the revoked sessions together; fails if the code was used meanwhile.
        var updated = await users.UpdateSecurityStampAsync(user);
        if (!updated.Succeeded)
            return Result<AuthTokens>.Failure(AuthErrors.InvalidRecoveryCode);

        return Result<AuthTokens>.Success(await StartSessionAsync(user, now, ct));
    }

    public async Task<Result<IReadOnlyList<string>>> RegenerateRecoveryCodesAsync(
        Guid userId, string password, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || !await users.CheckPasswordAsync(user, password))
            return Result<IReadOnlyList<string>>.Failure(AuthErrors.PasswordIncorrect);

        var oldCodes = await db.RecoveryCodes.Where(c => c.UserId == userId && c.ExpiresAt == null).ToListAsync(ct);
        db.RecoveryCodes.RemoveRange(oldCodes);

        var codes = AddRecoveryCodes(userId, time.GetUtcNow().UtcDateTime, RecoveryCodeCount, expiresAt: null);
        await db.SaveChangesAsync(ct);
        return Result<IReadOnlyList<string>>.Success(codes);
    }

    public async Task<Result<IssuedResetCode>> IssueResetCodeAsync(string userName, CancellationToken ct = default)
    {
        var user = await users.FindByNameAsync(userName);
        if (user is null)
            return Result<IssuedResetCode>.Failure(AuthErrors.UserNotFound);

        var now = time.GetUtcNow().UtcDateTime;
        var expiresAt = now + AdminResetCodeLifetime;
        var code = AddRecoveryCodes(user.Id, now, count: 1, expiresAt)[0];
        await db.SaveChangesAsync(ct);
        return Result<IssuedResetCode>.Success(new IssuedResetCode(code, expiresAt));
    }

    private List<string> AddRecoveryCodes(Guid userId, DateTime now, int count, DateTime? expiresAt)
    {
        var codes = new List<string>(count);
        for (var i = 0; i < count; i++)
        {
            var code = OneTimeCodes.Generate();
            codes.Add(code);
            db.RecoveryCodes.Add(new RecoveryCode
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                CodeHash = OneTimeCodes.Hash(code),
                CreatedAt = now,
                ExpiresAt = expiresAt,
            });
        }

        return codes;
    }

    private async Task<Error?> ValidatePasswordAsync(AppUser user, string password)
    {
        var errors = new List<IdentityError>();
        foreach (var validator in users.PasswordValidators)
        {
            var result = await validator.ValidateAsync(users, user, password);
            errors.AddRange(result.Errors);
        }

        return errors.Count == 0
            ? null
            : AuthErrors.WeakPassword(string.Join(" ", errors.Select(e => e.Description)));
    }

    private async Task RevokeAllSessionsAsync(Guid userId, DateTime now, CancellationToken ct)
    {
        var sessions = await db.UserSessions.Where(s => s.UserId == userId && s.RevokedAt == null).ToListAsync(ct);
        foreach (var session in sessions)
            session.RevokedAt = now;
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

        var passwordErrors = list.Where(e => e.Code.StartsWith("Password", StringComparison.Ordinal)).ToList();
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
