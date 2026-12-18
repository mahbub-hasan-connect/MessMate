using MessMate.Application.Common.Exceptions;
using MessMate.Application.Features.Bills;
using MessMate.Application.Features.Meals;
using MessMate.Application.Features.Messes;
using MessMate.Application.Features.Profiles;
using MessMate.Domain.Common;
using MessMate.Domain.Enums;
using MessMate.Tests.Application.Fakes;

namespace MessMate.Tests.Application;

/// <summary>
/// Shared bills: totals, equal and custom splits, payments and privacy. The clock is
/// 23 Nov 2026, 15:00 Bangladesh time; the Manager and Alice moved in that day.
/// </summary>
public sealed class BillServiceTests
{
    private static readonly DateOnly Today = new(2026, 11, 23);

    private readonly FixedTimeProvider _clock = new(new DateTime(2026, 11, 23, 15, 0, 0));
    private readonly FakeMessRepository _messes = new();
    private readonly FakeMemberProfileRepository _profiles = new();
    private readonly FakeMonthRepository _months = new();
    private readonly FakeMealRepository _meals = new();
    private readonly FakeEditPermissionRepository _permissions = new();
    private readonly FakeBillRepository _bills = new();
    private readonly FakeAuditLogRepository _audit = new();

    private readonly MessService _messService;
    private readonly BillService _billService;

    private readonly Guid _managerId = Guid.NewGuid();
    private readonly Guid _aliceId = Guid.NewGuid();
    private Guid _messId;
    private Guid _managerMemberId;
    private Guid _aliceMemberId;

    public BillServiceTests()
    {
        _messService = new MessService(_messes, _profiles, _clock);
        var mealService = new MealService(_messes, _months, _meals, _permissions, _audit, _profiles, _clock);
        _billService = new BillService(_messes, _months, _bills, mealService, _audit, _profiles, _clock);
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
        _managerMemberId = mess.MyMemberId;
        _aliceMemberId = (await _messService.JoinAsync(_aliceId, new JoinMessRequest(mess.JoinCode!, 1))).MemberId;
    }

    private async Task<(Guid UserId, Guid MemberId)> AddBobAsync()
    {
        var bobId = Guid.NewGuid();
        await new ProfileService(_profiles).SubmitAsync(bobId, new SubmitProfileRequest(
            "Bob", "01711111111", "Dhaka", "Guardian", "01722222222", "Emergency", "01733333333", "Dhaka University"));
        var mess = await _messService.GetDetailsAsync(_managerId, _messId);
        return (bobId, (await _messService.JoinAsync(bobId, new JoinMessRequest(mess.JoinCode!, 1))).MemberId);
    }

    private Task<BillResponse> RecordAsync(
        BillCategory category,
        decimal amount,
        Guid? userId = null,
        params (Guid MemberId, decimal Amount)[] fixedShares) =>
        _billService.RecordAsync(userId ?? _managerId, _messId, new RecordBillRequest(
            category, amount, Today, null, fixedShares.Select(s => new BillShareRequest(s.MemberId, s.Amount)).ToList()));

    private Task<BillResponse> RecordCustomAsync(string name, decimal amount) =>
        _billService.RecordAsync(_managerId, _messId, new RecordBillRequest(BillCategory.Custom, amount, Today, null, null, name));

    private static decimal ShareOf(MyBillsResponse mine, BillCategory category) => mine.Lines.Single(l => l.Category == category).Share;

    [Fact]
    public async Task TotalsBoard_ShowsEachKindOfBill_FlatRentFirst()
    {
        await SetUpAsync();

        await RecordAsync(BillCategory.Electricity, 1000);
        await RecordAsync(BillCategory.Electricity, 500);
        await RecordAsync(BillCategory.Rent, 20000);
        await RecordAsync(BillCategory.Gas, 2000);
        var month = await _billService.ListMonthAsync(_managerId, _messId, 2026, 11);

        Assert.Equal(23500m, month.Total);
        Assert.Equal(
            [new CategoryTotal(BillCategory.Rent, 20000m), new CategoryTotal(BillCategory.Electricity, 1500m), new CategoryTotal(BillCategory.Gas, 2000m)],
            month.Categories);
        Assert.Equal(4, month.Bills.Count);
        Assert.Contains(_audit.Entries, e => e.Action == "BillRecorded");
    }

    [Fact]
    public async Task EqualSplit_SharesAlwaysAddUpToTheBill()
    {
        await SetUpAsync();
        var (bobId, _) = await AddBobAsync();
        await RecordAsync(BillCategory.Gas, 1000);

        var manager = await _billService.GetMineAsync(_managerId, _messId, 2026, 11);
        var alice = await _billService.GetMineAsync(_aliceId, _messId, 2026, 11);
        var bob = await _billService.GetMineAsync(bobId, _messId, 2026, 11);

        // 1000 ÷ 3: the leftover paisa goes to the first resident (the Manager).
        Assert.Equal((333.34m, 333.33m, 333.33m), (ShareOf(manager, BillCategory.Gas), ShareOf(alice, BillCategory.Gas), ShareOf(bob, BillCategory.Gas)));
        Assert.Equal(1000m, manager.Total + alice.Total + bob.Total);
    }

    [Fact]
    public async Task CustomShare_MasterBedPaysMore_TheOthersSplitTheRestEqually()
    {
        await SetUpAsync();
        var (bobId, _) = await AddBobAsync();

        var bill = await RecordAsync(BillCategory.Rent, 20000, null, (_aliceMemberId, 8000));

        Assert.True(bill.IsCustomSplit);
        Assert.Equal(new BillShareResponse(_aliceMemberId, "Alice", 8000m), Assert.Single(bill.FixedShares));

        var alice = await _billService.GetMineAsync(_aliceId, _messId, 2026, 11);
        var bob = await _billService.GetMineAsync(bobId, _messId, 2026, 11);
        Assert.Equal(new MemberBillShare(BillCategory.Rent, 8000m, IsCustom: true), Assert.Single(alice.Lines));
        Assert.Equal(new MemberBillShare(BillCategory.Rent, 6000m, IsCustom: false), Assert.Single(bob.Lines));
    }

    [Fact]
    public async Task CustomShares_ForEveryone_MustAddUpToTheBill()
    {
        await SetUpAsync();

        await Assert.ThrowsAsync<DomainException>(() =>
            RecordAsync(BillCategory.Rent, 20000, null, (_managerMemberId, 9000), (_aliceMemberId, 9000)));

        await RecordAsync(BillCategory.Rent, 20000, null, (_managerMemberId, 11000), (_aliceMemberId, 9000));
        Assert.Equal(1, _bills.Count);
    }

    [Fact]
    public async Task CustomShares_MoreThanTheBill_AreRejected()
    {
        await SetUpAsync();

        await Assert.ThrowsAsync<DomainException>(() => RecordAsync(BillCategory.Gas, 1000, null, (_aliceMemberId, 1500)));
        Assert.Equal(0, _bills.Count);
    }

    [Fact]
    public async Task CustomShare_ForSomeoneNotLivingHereThatMonth_IsRejected()
    {
        await SetUpAsync();

        await Assert.ThrowsAsync<DomainException>(() => RecordAsync(BillCategory.Gas, 1000, null, (Guid.NewGuid(), 100)));
    }

    [Fact]
    public async Task Payments_TurnDueIntoPartlyPaid_ThenPaid()
    {
        await SetUpAsync();
        await RecordAsync(BillCategory.Rent, 10000);

        var before = await _billService.GetMineAsync(_aliceId, _messId, 2026, 11);
        Assert.Equal((5000m, 0m, 5000m, BillPaymentStatus.Due), (before.Total, before.Paid, before.Due, before.Status));

        await _billService.RecordPaymentAsync(_managerId, _messId, new RecordBillPaymentRequest(_aliceMemberId, 2026, 11, 2000, Today, "bKash"));
        var partly = await _billService.GetMineAsync(_aliceId, _messId, 2026, 11);
        Assert.Equal((2000m, 3000m, BillPaymentStatus.PartlyPaid), (partly.Paid, partly.Due, partly.Status));

        // No amount = "mark as paid": records what is still due.
        var rest = await _billService.RecordPaymentAsync(_managerId, _messId, new RecordBillPaymentRequest(_aliceMemberId, 2026, 11, null, Today, null));
        Assert.Equal(3000m, rest.Amount);

        var paid = await _billService.GetMineAsync(_aliceId, _messId, 2026, 11);
        Assert.Equal((0m, BillPaymentStatus.Paid, 2), (paid.Due, paid.Status, paid.Payments.Count));
        Assert.Contains(_audit.Entries, e => e.Action == "BillPaymentRecorded");
        Assert.Equal([2000m, 3000m], (await _billService.ListMonthAsync(_managerId, _messId, 2026, 11)).Payments.Select(p => p.Amount));
    }

    [Fact]
    public async Task ManagerView_ShowsEveryMembersSharesPaidAndDue()
    {
        await SetUpAsync();
        await RecordAsync(BillCategory.Rent, 10000, null, (_aliceMemberId, 6000));
        await RecordAsync(BillCategory.Electricity, 1000);
        await _billService.RecordPaymentAsync(_managerId, _messId, new RecordBillPaymentRequest(_aliceMemberId, 2026, 11, null, Today, null));

        var rows = await _billService.GetMembersAsync(_managerId, _messId, 2026, 11);

        var alice = rows.Single(r => r.MemberId == _aliceMemberId);
        var manager = rows.Single(r => r.MemberId == _managerMemberId);
        Assert.Equal((6500m, 6500m, 0m, BillPaymentStatus.Paid), (alice.Total, alice.Paid, alice.Due, alice.Status));
        Assert.Equal((4500m, BillPaymentStatus.Due), (manager.Due, manager.Status));
    }

    [Fact]
    public async Task Members_SeeOnlyTheirOwnBills_EverythingElseIsForbidden()
    {
        await SetUpAsync();
        var bill = await RecordAsync(BillCategory.Rent, 10000);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _billService.ListMonthAsync(_aliceId, _messId, 2026, 11));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _billService.GetMembersAsync(_aliceId, _messId, 2026, 11));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => RecordAsync(BillCategory.Gas, 500, _aliceId));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _billService.DeleteAsync(_aliceId, _messId, bill.BillId));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _billService.RecordPaymentAsync(
            _aliceId, _messId, new RecordBillPaymentRequest(_aliceMemberId, 2026, 11, 100, Today, null)));

        var mine = await _billService.GetMineAsync(_aliceId, _messId, 2026, 11);
        Assert.Equal(5000m, mine.Total);
        Assert.All(mine.Payments, p => Assert.Equal(_aliceMemberId, p.MemberId));
    }

    [Fact]
    public async Task Manager_DeletesBill_AndItIsAudited()
    {
        await SetUpAsync();
        var bill = await RecordAsync(BillCategory.Internet, 1000);

        await _billService.DeleteAsync(_managerId, _messId, bill.BillId);

        Assert.Equal(0, _bills.Count);
        Assert.Contains(_audit.Entries, e => e.Action == "BillDeleted");
    }

    [Fact]
    public async Task ClosedMonth_IsLocked_ForRecordingAndDeleting()
    {
        await SetUpAsync();
        var bill = await RecordAsync(BillCategory.Electricity, 1200);
        (await _months.FindAsync(_messId, 2026, 11))!.Close(0m, _clock.GetUtcNow().UtcDateTime);

        await Assert.ThrowsAsync<DomainException>(() => RecordAsync(BillCategory.Gas, 500));
        await Assert.ThrowsAsync<DomainException>(() => _billService.DeleteAsync(_managerId, _messId, bill.BillId));
    }

    [Fact]
    public async Task CopyPreviousMonth_RepeatsAmountsAndCustomShares_IntoAnEmptyMonth()
    {
        await SetUpAsync();
        await RecordAsync(BillCategory.Rent, 20000, null, (_aliceMemberId, 12000));
        await RecordAsync(BillCategory.Cook, 3000);
        _clock.SetLocal(new DateTime(2026, 12, 2, 10, 0, 0));

        var copies = await _billService.CopyPreviousMonthAsync(_managerId, _messId, new CopyBillsRequest(2026, 12));

        Assert.Equal(2, copies.Count);
        Assert.All(copies, c => Assert.Equal(new DateOnly(2026, 12, 1), c.Date));
        var alice = await _billService.GetMineAsync(_aliceId, _messId, 2026, 12);
        Assert.Equal(12000m, ShareOf(alice, BillCategory.Rent));
        await Assert.ThrowsAsync<DomainException>(() => _billService.CopyPreviousMonthAsync(_managerId, _messId, new CopyBillsRequest(2026, 12)));
    }

    [Fact]
    public async Task CustomBills_EachNameIsItsOwnKind_NamesMatchIgnoringCase()
    {
        await SetUpAsync();
        await RecordAsync(BillCategory.Rent, 20000);
        await RecordCustomAsync("Cleaning", 600);
        await RecordCustomAsync("cleaning", 400);
        await RecordCustomAsync("Security", 1000);

        var month = await _billService.ListMonthAsync(_managerId, _messId, 2026, 11);
        var board = await _billService.GetMembersAsync(_managerId, _messId, 2026, 11);
        var alice = await _billService.GetMineAsync(_aliceId, _messId, 2026, 11);

        Assert.Equal(
            [
                new CategoryTotal(BillCategory.Rent, 20000m),
                new CategoryTotal(BillCategory.Custom, 1000m, "Cleaning"),
                new CategoryTotal(BillCategory.Custom, 1000m, "Security"),
            ],
            month.Categories);
        Assert.Equal(["Cleaning", "Security"], board[0].Shares.Where(s => s.Category == BillCategory.Custom).Select(s => s.CustomName));
        Assert.Equal(500m, alice.Lines.Single(l => l.CustomName == "Cleaning").Share);
        Assert.Contains(month.Bills, b => b.CustomName == "Security");
    }

    [Fact]
    public async Task CopyPreviousMonth_KeepsCustomBillNames()
    {
        await SetUpAsync();
        await RecordCustomAsync("Security", 1000);
        _clock.SetLocal(new DateTime(2026, 12, 2, 10, 0, 0));

        var copies = await _billService.CopyPreviousMonthAsync(_managerId, _messId, new CopyBillsRequest(2026, 12));

        Assert.Equal("Security", Assert.Single(copies).CustomName);
    }

    [Fact]
    public async Task MyBills_ForAMonthBeforeMovingIn_AreEmpty()
    {
        await SetUpAsync();

        var mine = await _billService.GetMineAsync(_aliceId, _messId, 2026, 10);

        Assert.Equal((0m, BillPaymentStatus.NoBills), (mine.Total, mine.Status));
        Assert.Empty(mine.Lines);
    }
}
