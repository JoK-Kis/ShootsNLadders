using Microsoft.EntityFrameworkCore;
using ShootsNLadders.Core.Common;
using ShootsNLadders.Core.Errors;
using ShootsNLadders.Core.Interfaces;
using ShootsNLadders.Core.Services.Outputs;
using ShootsNLadders.Infrastructure.Data;

namespace ShootsNLadders.Infrastructure.Identity;

public sealed class InviteService(AppDbContext db, TimeProvider time) : IInviteService
{
    public async Task<CreatedInvite> CreateAsync(CancellationToken ct = default)
    {
        var code = OneTimeCodes.Generate();
        var invite = new Invite
        {
            Id = Guid.NewGuid(),
            CodeHash = OneTimeCodes.Hash(code),
            CreatedAt = time.GetUtcNow().UtcDateTime,
        };

        db.Invites.Add(invite);
        await db.SaveChangesAsync(ct);

        return new CreatedInvite(invite.Id, code, invite.CreatedAt);
    }

    public async Task<IReadOnlyList<InviteSummary>> ListAsync(CancellationToken ct = default)
        => await db.Invites
            .AsNoTracking()
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new InviteSummary(
                i.Id,
                i.CreatedAt,
                i.UsedAt,
                db.Users.Where(u => u.Id == i.UsedByUserId).Select(u => u.UserName).FirstOrDefault()))
            .ToListAsync(ct);

    public async Task<Result> RevokeAsync(Guid id, CancellationToken ct = default)
    {
        var invite = await db.Invites.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (invite is null)
            return Result.Failure(InviteErrors.NotFound);
        if (invite.UsedAt is not null)
            return Result.Failure(InviteErrors.AlreadyUsed);

        db.Invites.Remove(invite);
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }
}
