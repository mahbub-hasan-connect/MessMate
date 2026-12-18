using MessMate.Application.Common.Exceptions;
using MessMate.Application.Features.Bazar;
using MessMate.Application.Features.Bills;
using MessMate.Application.Features.Dashboard;
using MessMate.Application.Features.Deposits;
using MessMate.Application.Features.Meals;
using MessMate.Application.Features.Messes;
using MessMate.Application.Features.Profiles;
using MessMate.Application.Features.Settlement;
using MessMate.Domain.Common;
using MessMate.Domain.Enums;
using MessMate.Tests.Application.Fakes;

namespace MessMate.Tests.Application;

/// <summary>
/// A full November 2026 for a two-person mess, from meals and bazar to closing the month,
/// and the dashboard built from it.
/// Both the Manager and Alice move in on 1 Nov (Bangladesh time).
/// </summary>
public sealed class SettlementServiceTests
{
    private readonly FixedTimeProvider _clock = new(new DateTime(2026, 11, 1, 10, 0, 0));
    private readonly FakeMessRepository _messes = new();
    private readonly FakeMemberProfileRepository _profiles = new();
    private readonly FakeMonthRepository _months = new();
    private readonly FakeMealRepository _meals = new();
    private readonly FakeBazarRepository _bazar = new();
    private readonly FakeCatalogRepository _catalog = new();
    private readonly FakeDepositRepository _deposits = new();
    private readonly FakeBillRepository _bills = new();
    private readonly FakeEditPermissionRepository _permissions = new();
    private readonly FakeAuditLogRepository _audit = new();

    private readonly MessService _messService;
    private readonly MealService _mealService;
    private readonly BazarService _bazarService;
    private readonly DepositService _depositService;
    private readonly SettlementService _settlementService;

    private readonly Guid _managerId = Guid.NewGuid();
    private readonly Guid _aliceId = Guid.NewGuid();
    private Guid _messId;
    private Guid _managerMemberId;
    private Guid _aliceMemberId;

    public SettlementServiceTests()
    {
        _messService = new MessService(_messes, _profiles, _clock);
        _mealService = new MealService(_messes, _months, _meals, _permissions, _audit, _profiles, _clock);
        _bazarService = new BazarService(_messes, _months, _bazar, _catalog, _permissions, _audit, _profiles, _clock);
        _depositService = new DepositService(_messes, _months, _deposits, _audit, _profiles, _clock);
        _settlementService = new SettlementService(_messes, _months, _bazar, _deposits, _mealService, _audit, _clock);
    }

    private async Task SetUpAsync()
    {
        foreach (var (id, name) in new[] { (_managerId, "Manager"), (_aliceId, "Alice") })
        {
            await new ProfileService(_profiles).SubmitAsync(id, new SubmitProfileRequest(
                name, "01711111111", "Dhaka", "Guardian", "01722222222", "Emergency", "01733333333", "Dhaka University"));
        }

        var mess = await _messService.CreateAsync(_managerId, new CreateMessRequest("Green View Mess"));
        _messId = mess.MessId;

        var application = await _messService.JoinAsync(_aliceId, new JoinMessRequest(mess.JoinCode!, 1));
        _aliceMemberId = application.MemberId;
        _managerMemberId = (await _messes.FindByIdAsync(_messId))!.Manager!.Id;

        // Auto count: 2 meals a day for anyone who did not enter a count.
        await _messService.UpdateSettingsAsync(
            _managerId, _messId, new UpdateMessSettingsRequest(new TimeOnly(22, 0), 6, 0, 2));
    }

    /// <summary>
    /// November: Manager eats 2 meals × 30 days = 60; Alice is away 21–30 Nov (0 entered), so 40.
    /// Alice buys ৳4500 of rice (approved). Deposits: Manager ৳2000, Alice ৳3000.
    /// Meal rate = 4500 ÷ 100 = ৳45.
    /// </summary>
    private async Task PlayNovemberAsync(bool approveBazar = true)
    {
        await _mealService.SetMealsAsync(_managerId, _messId,
            new SetMealsRequest(_aliceMemberId, new DateOnly(2026, 11, 21), new DateOnly(2026, 11, 30), 0));

        _clock.SetLocal(new DateTime(2026, 11, 25, 12, 0, 0));
        var entry = await _bazarService.CreateAsync(_aliceId, _messId, new CreateBazarRequest(null, new DateOnly(2026, 11, 25), null,
            [new BazarLineRequest(null, "Rice", ItemCategory.Grocery, 50, MeasureUnit.Kg, null, 4500)]));
        if (approveBazar)
        {
            await _bazarService.ApproveAsync(_managerId, _messId, entry.EntryId);
        }

        await _depositService.RecordAsync(_managerId, _messId, new RecordDepositRequest(_managerMemberId, 2000, new DateOnly(2026, 11, 2), null));
        await _depositService.RecordAsync(_managerId, _messId, new RecordDepositRequest(_aliceMemberId, 3000, new DateOnly(2026, 11, 3), "bKash"));

        _clock.SetLocal(new DateTime(2026, 12, 1, 10, 0, 0));
    }

    [Fact]
    public async Task Settlement_CalculatesRateCostsAndBalances()
    {
        await SetUpAsync();
        await PlayNovemberAsync();

        var s = await _settlementService.GetAsync(_managerId, _messId, 2026, 11);

        Assert.Equal(4500m, s.TotalBazar);
        Assert.Equal(100, s.TotalMeals);
        Assert.Equal(45m, s.MealRate);
        Assert.Equal(5000m, s.TotalDeposits);
        Assert.Equal(500m, s.CashInHand);

        var manager = s.Members.Single(m => m.MemberId == _managerMemberId);
        var alice = s.Members.Single(m => m.MemberId == _aliceMemberId);
        Assert.Equal((60, 2700m, -700m), (manager.Meals, manager.MealCost, manager.Balance));
        Assert.Equal((40, 1800m, 1200m), (alice.Meals, alice.MealCost, alice.Balance));
    }

    [Fact]
    public async Task Settlement_IsTheSharedMealAccount_SoMembersSeeEveryRow()
    {
        await SetUpAsync();
        await PlayNovemberAsync();

        var s = await _settlementService.GetAsync(_aliceId, _messId, 2026, 11);

        Assert.Equal(45m, s.MealRate);
        Assert.Equal(2, s.Members.Count);
        Assert.Equal(1200m, s.Members.Single(m => m.MemberId == _aliceMemberId).Balance);
    }

    [Fact]
    public async Task OpenMonth_CountsOnlyMealsUpToToday()
    {
        await SetUpAsync();
        _clock.SetLocal(new DateTime(2026, 11, 10, 12, 0, 0));

        var s = await _settlementService.GetAsync(_managerId, _messId, 2026, 11);

        Assert.Equal(40, s.TotalMeals); // 2 members × 2 auto meals × 10 days (1–10 Nov)
    }

    [Fact]
    public async Task PendingBazar_IsNotCounted_AndBlocksClosing()
    {
        await SetUpAsync();
        await PlayNovemberAsync(approveBazar: false);

        var s = await _settlementService.GetAsync(_managerId, _messId, 2026, 11);
        Assert.Equal(0m, s.TotalBazar);
        Assert.Equal(4500m, s.PendingBazar);
        Assert.Equal(1, s.PendingBazarCount);

        await Assert.ThrowsAsync<DomainException>(() =>
            _settlementService.CloseMonthAsync(_managerId, _messId, new CloseMonthRequest(2026, 11)));
    }

    [Fact]
    public async Task CloseMonth_FixesRate_LocksRecords_AndIsAudited()
    {
        await SetUpAsync();
        await PlayNovemberAsync();

        var closed = await _settlementService.CloseMonthAsync(_managerId, _messId, new CloseMonthRequest(2026, 11));

        Assert.Equal(MonthStatus.Closed, closed.Status);
        Assert.Equal(45m, (await _months.FindAsync(_messId, 2026, 11))!.MealRate);
        Assert.Contains(_audit.Entries, e => e.Action == "MonthClosed");

        // Records of a closed month can no longer change.
        await Assert.ThrowsAsync<DomainException>(() => _depositService.RecordAsync(
            _managerId, _messId, new RecordDepositRequest(_aliceMemberId, 100, new DateOnly(2026, 11, 30), null)));
        await Assert.ThrowsAsync<DomainException>(() => _mealService.SetMealsAsync(_managerId, _messId,
            new SetMealsRequest(_aliceMemberId, new DateOnly(2026, 11, 30), new DateOnly(2026, 11, 30), 2)));
        await Assert.ThrowsAsync<DomainException>(() =>
            _settlementService.CloseMonthAsync(_managerId, _messId, new CloseMonthRequest(2026, 11)));
    }

    [Fact]
    public async Task CloseMonth_BeforeItEnds_IsRejected()
    {
        await SetUpAsync();
        _clock.SetLocal(new DateTime(2026, 11, 30, 23, 0, 0));

        await Assert.ThrowsAsync<DomainException>(() =>
            _settlementService.CloseMonthAsync(_managerId, _messId, new CloseMonthRequest(2026, 11)));
    }

    [Fact]
    public async Task CloseMonth_ByMember_IsForbidden()
    {
        await SetUpAsync();
        await PlayNovemberAsync();

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            _settlementService.CloseMonthAsync(_aliceId, _messId, new CloseMonthRequest(2026, 11)));
    }

    private DashboardService NewDashboardService() => new(
        _messes,
        _months,
        _bazar,
        _settlementService,
        _mealService,
        new BillService(_messes, _months, _bills, _mealService, _audit, _profiles, _clock),
        _clock);

    [Fact]
    public async Task ManagerDashboard_ShowsTheWholeMessAndSpending()
    {
        await SetUpAsync();
        await PlayNovemberAsync();

        var d = await NewDashboardService().GetAsync(_managerId, _messId, 2026, 11);

        Assert.Equal("Green View Mess", d.MessName);
        Assert.Equal(45m, d.MealRate);
        Assert.Equal(500m, d.CashInHand);
        Assert.Equal(2, d.Members.Count);
        Assert.Null(d.MealsToday); // today is 1 Dec, not in November
        Assert.Equal(new CategorySpend(ItemCategory.Grocery, 4500m), Assert.Single(d.BazarByCategory));
        Assert.Equal(new DailySpend(new DateOnly(2026, 11, 25), 4500m), Assert.Single(d.DailyBazar));
    }

    [Fact]
    public async Task GeneralDashboard_IsVisibleToMembers_ButNotToOutsiders()
    {
        await SetUpAsync();
        await PlayNovemberAsync();

        var d = await NewDashboardService().GetAsync(_aliceId, _messId, 2026, 11);

        Assert.Equal(2, d.Members.Count);
        Assert.Equal(new ItemSpend("Rice", 4500m), Assert.Single(d.BazarByItem));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => NewDashboardService().GetAsync(Guid.NewGuid(), _messId, 2026, 11));
    }

    [Fact]
    public async Task MyDashboard_ShowsOnlyMyNumbers_AndNetBalanceAfterBillsStillDue()
    {
        await SetUpAsync();
        await PlayNovemberAsync();
        _clock.SetLocal(new DateTime(2026, 11, 30, 10, 0, 0)); // bills can only be added to an open month
        var bills = new BillService(_messes, _months, _bills, _mealService, _audit, _profiles, _clock);
        await bills.RecordAsync(_managerId, _messId, new RecordBillRequest(
            BillCategory.Rent, 7000, new DateOnly(2026, 11, 30), null, [new BillShareRequest(_aliceMemberId, 3500)]));
        await bills.RecordAsync(_managerId, _messId, new RecordBillRequest(BillCategory.Electricity, 1000, new DateOnly(2026, 11, 30), null));
        await bills.RecordPaymentAsync(_managerId, _messId, new RecordBillPaymentRequest(_aliceMemberId, 2026, 11, 1000, new DateOnly(2026, 11, 30), null));
        _clock.SetLocal(new DateTime(2026, 12, 1, 10, 0, 0));

        var d = await NewDashboardService().GetMineAsync(_aliceId, _messId, 2026, 11);

        Assert.Equal(MemberRole.Member, d.Role);
        Assert.Equal((40, 45m, 1800m, 3000m), (d.Meals, d.MealRate, d.MealCost, d.Deposit));
        Assert.Equal(1200m, d.MealBalance);              // 3000 deposit − 1800 meal cost
        Assert.Equal((3500m, 500m, 4000m), (d.Rent, d.BillShares, d.OtherBills));
        Assert.Equal((1000m, 3000m, BillPaymentStatus.PartlyPaid), (d.BillsPaid, d.BillsDue, d.BillsStatus));
        Assert.Equal(-1800m, d.NetBalance);              // 1200 − 3000 still due: Alice must pay 1800
        Assert.Null(d.MyMealsToday);
    }

    [Fact]
    public async Task ManagerDashboard_CountsEveryonesMealsToday_MyDashboardOnlyMine()
    {
        await SetUpAsync();
        _clock.SetLocal(new DateTime(2026, 11, 22, 9, 0, 0));
        await _mealService.SetMealsAsync(_managerId, _messId,
            new SetMealsRequest(_aliceMemberId, new DateOnly(2026, 11, 22), new DateOnly(2026, 11, 22), 3));

        var manager = await NewDashboardService().GetAsync(_managerId, _messId, 2026, 11);
        var alice = await NewDashboardService().GetMineAsync(_aliceId, _messId, 2026, 11);

        Assert.Equal(5, manager.MealsToday); // Manager 2 (auto) + Alice 3 (entered)
        Assert.Equal(3, alice.MyMealsToday);
    }
}
