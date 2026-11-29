namespace ShootsNLadders.Core.Services.Inputs;

public sealed record RegisterInput(string UserName, string Password, string InviteCode, string TimeZone);
