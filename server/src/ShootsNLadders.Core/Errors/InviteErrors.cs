using ShootsNLadders.Core.Common;

namespace ShootsNLadders.Core.Errors;

public static class InviteErrors
{
    public static readonly Error NotFound = new(
        "invite.not_found",
        "No invite exists with this id.",
        ErrorType.NotFound);

    public static readonly Error AlreadyUsed = new(
        "invite.already_used",
        "Used invites can't be revoked.",
        ErrorType.Conflict);
}
