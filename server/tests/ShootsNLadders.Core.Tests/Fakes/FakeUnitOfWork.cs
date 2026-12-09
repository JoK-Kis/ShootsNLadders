using ShootsNLadders.Core.Common;
using ShootsNLadders.Core.Interfaces;

namespace ShootsNLadders.Core.Tests.Fakes;

public sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public bool ThrowUniqueConstraint { get; set; }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        if (ThrowUniqueConstraint)
            throw new UniqueConstraintException("Simulated unique constraint failure.");

        SaveCount++;
        return Task.FromResult(1);
    }
}
