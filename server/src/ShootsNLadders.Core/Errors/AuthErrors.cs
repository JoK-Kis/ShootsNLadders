using ShootsNLadders.Core.Common;

namespace ShootsNLadders.Core.Errors;

public static class AuthErrors
{
    public static readonly Error InvalidCredentials = new(
        "auth.invalid_credentials",
        "Invalid username or password.",
        ErrorType.Unauthorized);

    public static readonly Error InvalidRefreshToken = new(
        "auth.invalid_refresh_token",
        "The session has expired or is invalid. Please log in again.",
        ErrorType.Unauthorized);

    public static readonly Error UserNameTaken = new(
        "auth.username_taken",
        "This username is already taken.",
        ErrorType.Conflict);

    public static readonly Error InvalidInvite = new(
        "auth.invalid_invite",
        "The invite code is invalid, already used or expired.",
        ErrorType.Validation);

    public static Error InvalidUserName(string details) => new(
        "auth.invalid_username",
        details,
        ErrorType.Validation);

    public static Error WeakPassword(string details) => new(
        "auth.weak_password",
        details,
        ErrorType.Validation);
}
