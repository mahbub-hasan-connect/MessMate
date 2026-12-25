using MessMate.Application;
using MessMate.Application.Common.Interfaces;
using MessMate.Application.Features.Bazar;
using MessMate.Application.Features.Bills;
using MessMate.Application.Features.Messes;
using MessMate.Application.Features.Permissions;
using MessMate.Application.Features.Settlement;
using MessMate.DemoData;
using MessMate.Domain.Common;
using MessMate.Domain.Enums;
using MessMate.Tests.Application.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace MessMate.Tests.DemoData;

/// <summary>The demo data must hold every case on whatever day of the month it is added.</summary>
public class DemoSeederTests
{
    public static TheoryData<string> Moments => new(
        "2026-12-26T05:30:00+06:00", // usual
        "2027-01-01T00:20:00+06:00", // first minutes of a month and year
        "2027-02-28T23:50:00+06:00", // last minutes, after the meal cut-off
        "2027-03-31T12:00:00+06:00", // the month before is short
        "2028-02-29T12:00:00+06:00");

    [Theory]
    [MemberData(nameof(Moments))]
    public async Task Every_case_is_there_on_any_day(string now)
    {
        var (services, clock) = await SeedAsync(now);
        var (userId, messId) = await ManagerOfAsync(services, DemoPeople.Manager);
        int year = clock.Today.Year, month = clock.Today.Month;

        var bazar = await services.GetRequiredService<BazarService>().ListMonthAsync(userId, messId, year, month);
        Assert.Equal(Enum.GetValues<BazarStatus>(), bazar.Entries.Select(e => e.Status).Distinct().Order());

        var bills = await services.GetRequiredService<BillService>().GetMembersAsync(userId, messId, year, month);
        Assert.Equal(
            [BillPaymentStatus.Due, BillPaymentStatus.PartlyPaid, BillPaymentStatus.Paid],
            bills.Select(b => b.Status).Distinct().Order());
        Assert.Contains(bills, b => b.Paid > b.Total);

        var billMonth = await services.GetRequiredService<BillService>().ListMonthAsync(userId, messId, year, month);
        Assert.Equal(Enum.GetValues<BillCategory>(), billMonth.Bills.Select(b => b.Category).Distinct().Order());

        var balances = (await services.GetRequiredService<SettlementService>().GetAsync(userId, messId, year, month)).Members;
        Assert.Contains(balances, m => m.Balance < 0);
        Assert.Contains(balances, m => m.Balance is > 0 and < 500);
        Assert.Contains(balances, m => m.Balance > 500);

        var requests = await services.GetRequiredService<JoinRequestService>().ListPendingAsync(userId, messId);
        Assert.Equal(2, requests.Count);

        var permissions = await services.GetRequiredService<PermissionService>().ListAsync(userId, messId);
        Assert.Equal(Enum.GetValues<PermissionStatus>(), permissions.Select(p => p.Status).Distinct().Order());
        Assert.Contains(permissions, p => p.Status == PermissionStatus.Granted && !p.IsActive);
        Assert.Contains(permissions, p => p.IsActive);
    }

    [Fact]
    public async Task Past_months_are_closed_open_or_blocked()
    {
        var (services, clock) = await SeedAsync("2026-12-26T05:30:00+06:00");
        var settlement = services.GetRequiredService<SettlementService>();
        clock.SetToNow();

        var (userId, messId) = await ManagerOfAsync(services, DemoPeople.Manager);
        var november = await settlement.GetAsync(userId, messId, 2026, 11);
        Assert.Equal(MonthStatus.Closed, november.Status);
        Assert.Contains(november.Members, m => m.Balance == 0 && m.Meals > 0);
        Assert.Equal(MonthStatus.Closed, (await settlement.GetAsync(userId, messId, 2026, 10)).Status);

        var (otherUser, otherMess) = await ManagerOfAsync(services, DemoPeople.Manager2);
        await Assert.ThrowsAsync<DomainException>(() => settlement.CloseMonthAsync(otherUser, otherMess, new CloseMonthRequest(2026, 11)));
        Assert.Equal(MonthStatus.Closed, (await settlement.CloseMonthAsync(otherUser, otherMess, new CloseMonthRequest(2026, 10))).Status);
        Assert.True((await settlement.GetAsync(otherUser, otherMess, 2026, 12)).CashInHand < 0);
    }

    private static async Task<(IServiceProvider Services, DemoClock Clock)> SeedAsync(string now)
    {
        var clock = new DemoClock(DateTimeOffset.Parse(now, System.Globalization.CultureInfo.InvariantCulture));
        var services = new ServiceCollection()
            .AddApplication()
            .AddSingleton<TimeProvider>(clock)
            .AddSingleton<IMessRepository, FakeMessRepository>()
            .AddSingleton<IMonthRepository, FakeMonthRepository>()
            .AddSingleton<IMealRepository, FakeMealRepository>()
            .AddSingleton<IBazarRepository, FakeBazarRepository>()
            .AddSingleton<IBillRepository, FakeBillRepository>()
            .AddSingleton<ICatalogRepository, FakeCatalogRepository>()
            .AddSingleton<IDepositRepository, FakeDepositRepository>()
            .AddSingleton<IEditPermissionRepository, FakeEditPermissionRepository>()
            .AddSingleton<IAuditLogRepository, FakeAuditLogRepository>()
            .AddSingleton<IMemberProfileRepository, FakeMemberProfileRepository>()
            .AddSingleton<IMemberDocumentRepository, FakeMemberDocumentRepository>()
            .AddSingleton<IFileStore, FakeFileStore>()
            .AddSingleton<IUserAccountService, FakeUserAccountService>()
            .BuildServiceProvider();
        await new DemoSeeder(services, clock).SeedAsync();
        return (services, clock);
    }

    private static async Task<(Guid UserId, Guid MessId)> ManagerOfAsync(IServiceProvider services, DemoPerson manager)
    {
        var userId = await services.GetRequiredService<IUserAccountService>().FindIdByEmailAsync(manager.Email);
        var messes = await services.GetRequiredService<MessService>().GetMyMessesAsync(userId!.Value);
        return (userId.Value, messes.Single().MessId);
    }
}
