namespace ShootsNLadders.Core.Services.Outputs;

public sealed record Registration(AuthTokens Tokens, IReadOnlyList<string> RecoveryCodes);
