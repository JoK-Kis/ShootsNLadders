namespace ShootsNLadders.Core.Services.Inputs;

public sealed record ResetPasswordInput(string UserName, string RecoveryCode, string NewPassword);
