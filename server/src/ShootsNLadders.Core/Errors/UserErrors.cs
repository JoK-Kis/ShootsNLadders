using ShootsNLadders.Core.Common;

namespace ShootsNLadders.Core.Errors;

public static class UserErrors
{
    public static readonly Error InvalidTimeZone = new(
        "user.invalid_time_zone",
        "Unknown time zone. Use an IANA id like \"Europe/Vilnius\".",
        ErrorType.Validation);
}
