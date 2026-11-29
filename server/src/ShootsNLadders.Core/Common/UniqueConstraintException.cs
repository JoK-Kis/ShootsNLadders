namespace ShootsNLadders.Core.Common;

public sealed class UniqueConstraintException(string message, Exception? innerException = null)
    : Exception(message, innerException);
