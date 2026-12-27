using MessMate.Application.Common.Interfaces;
using MessMate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MessMate.DemoData;

/// <summary>Takes the demo accounts and their messes out again. Everything else in the database stays.</summary>
internal sealed class DemoRemover(AppDbContext db, IFileStore files)
{
    /// <summary>What a removal would delete, or why it is refused.</summary>
    /// <param name="UserIds">The demo accounts found.</param>
    /// <param name="Messes">Messes run by a demo account.</param>
    /// <param name="OutsidePeople">How many people who are not demo accounts are in those messes.</param>
    /// <param name="OtherMesses">Messes of other people that a demo account belongs to; these block the removal.</param>
    internal sealed record Plan(
        IReadOnlyList<Guid> UserIds,
        IReadOnlyList<(Guid Id, string Name)> Messes,
        int OutsidePeople,
        IReadOnlyList<string> OtherMesses);

    public async Task<Plan> PlanAsync()
    {
        var emails = DemoPeople.All.Select(p => p.Email).ToArray();
        var userIds = await db.Users.Where(u => emails.Contains(u.Email)).Select(u => u.Id).ToArrayAsync();
        var messes = await db.Messes.Include(m => m.Members)
            .Where(m => m.Members.Any(x => userIds.Contains(x.UserId)))
            .AsNoTracking()
            .ToListAsync();
        var own = messes.Where(m => m.Manager is { } manager && userIds.Contains(manager.UserId)).ToList();
        return new Plan(
            userIds,
            own.Select(m => (m.Id, m.Name)).ToList(),
            own.SelectMany(m => m.Members).Select(m => m.UserId).Except(userIds).Count(),
            messes.Except(own).Select(m => m.Name).ToList());
    }

    public async Task RemoveAsync(Plan plan)
    {
        var userIds = plan.UserIds.ToArray();
        var messIds = plan.Messes.Select(m => m.Id).ToArray();
        var storedFiles = await db.MemberDocuments.Where(d => userIds.Contains(d.UserId)).Select(d => d.StorageKey).ToListAsync();

        await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync();

            // Children first: a month or a member cannot go while records still point at it.
            await db.BazarEntries.Where(e => messIds.Contains(e.MessId)).ExecuteDeleteAsync();
            await db.Bills.Where(b => messIds.Contains(b.MessId)).ExecuteDeleteAsync();
            await db.BillPayments.Where(p => messIds.Contains(p.MessId)).ExecuteDeleteAsync();
            await db.Deposits.Where(d => messIds.Contains(d.MessId)).ExecuteDeleteAsync();
            await db.MealEntries.Where(e => db.MonthPeriods.Any(m => m.Id == e.MonthPeriodId && messIds.Contains(m.MessId))).ExecuteDeleteAsync();
            await db.EditPermissions.Where(p => messIds.Contains(p.MessId)).ExecuteDeleteAsync();
            await db.ProfileChangeRequests.Where(r => messIds.Contains(r.MessId)).ExecuteDeleteAsync();
            await db.JoinRequests.Where(r => messIds.Contains(r.MessId) || userIds.Contains(r.UserId)).ExecuteDeleteAsync();
            await db.AuditLogs.Where(a => messIds.Contains(a.MessId)).ExecuteDeleteAsync();
            await db.CatalogItems.Where(i => messIds.Contains(i.MessId)).ExecuteDeleteAsync();
            await db.MonthPeriods.Where(m => messIds.Contains(m.MessId)).ExecuteDeleteAsync();
            await db.MessMembers.Where(m => messIds.Contains(m.MessId)).ExecuteDeleteAsync();
            await db.Messes.Where(m => messIds.Contains(m.Id)).ExecuteDeleteAsync();
            await db.MemberDocuments.Where(d => userIds.Contains(d.UserId)).ExecuteDeleteAsync();
            await db.MemberProfiles.Where(p => userIds.Contains(p.UserId)).ExecuteDeleteAsync();
            await db.Users.Where(u => userIds.Contains(u.Id)).ExecuteDeleteAsync();
            await transaction.CommitAsync();
        });

        foreach (var key in storedFiles)
        {
            await files.DeleteAsync(key);
        }
    }
}
