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
/// Shared bills and "my bills". The clock is 23 Nov 2026, 15:00 Bangladesh time;
/// the Manager and Alice moved in that day, so both lived in the mess in November.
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
    private Guid _aliceMemberId;

    public BillServiceTests()
    {
        _messService = new MessService(_messes, _profiles, _clock);
        var mealService = new MealService(_messes, _months, _meals, _permissions, _audit, _profiles, _clock);
        _billService = new BillService(_messes, _months, _bills, mealService, _audit, _clock);
    }

    private async Task SetUpAsync()
    {
        foreach (var (id, name) in new[] { (_managerId, "Manager"), (_aliceId, "Alice") })
        {
            await new ProfileService(_profiles).SubmitAsync(id, new SubmitProfileRequest(
                name, "+8801711111111", "Dhaka", "Guardian", "+8801722222222", "Emergency", "+8801733333333", null));
        }

        var mess = await _messService.CreateAsync(_managerId, new CreateMessRequest("Green View Mess"));
        _messId = mess.MessId;

        var application = await _messService.ApplyAsync(_aliceId, new ApplyToJoinRequest(mess.JoinCode!, null));
        await _messService.ApproveAsync(_managerId, _messId, application.MemberId, new MembershipDecisionRequest(null));
        await _messService.ActivateAsync(_managerId, _messId, application.MemberId);
        _aliceMemberId = application.MemberId;
    }

    private Task<BillResponse> RecordAsync(BillCategory category, decimal amount, Guid? userId = null) =>
        _billService.RecordAsync(userId ?? _managerId, _messId, new RecordBillRequest(category, amount, Today, null));

    [Fact]
    public async Task Manager_RecordsBills_AndEveryMemberSeesTheMonthWithTotal()
    {
        await SetUpAsync();

        await RecordAsync(BillCategory.Electricity, 1200);
        await RecordAsync(BillCategory.Cook, 3000);
        var month = await _billService.ListMonthAsync(_aliceId, _messId, 2026, 11);

        Assert.Equal(4200m, month.Total);
        Assert.Equal(2, month.Bills.Count);
        Assert.Contains(_audit.Entries, e => e.Action == "BillRecorded");
    }

    [Fact]
    public async Task Member_CannotRecordOrDeleteBills()
    {
        await SetUpAsync();
        var bill = await RecordAsync(BillCategory.Gas, 1080);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => RecordAsync(BillCategory.Gas, 500, _aliceId));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _billService.DeleteAsync(_aliceId, _messId, bill.BillId));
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
    public async Task MyBills_ShowRent_AndAnEqualShareOfEachCategory()
    {
        await SetUpAsync();
        await _messService.SetRentAsync(_managerId, _messId, _aliceMemberId, new SetRentRequest(3500));
        await RecordAsync(BillCategory.Electricity, 1000);
        await RecordAsync(BillCategory.Electricity, 500);
        await RecordAsync(BillCategory.Cook, 3000);
        await RecordAsync(BillCategory.EidBonus, 1001);

        var mine = await _billService.GetMineAsync(_aliceId, _messId, 2026, 11);

        Assert.Equal(2, mine.ResidentCount);
        Assert.Equal(3500m, mine.Rent);
        Assert.Equal(
            [
                new MyBillLine(BillCategory.Electricity, 1500m, 750m),
                new MyBillLine(BillCategory.Cook, 3000m, 1500m),
                new MyBillLine(BillCategory.EidBonus, 1001m, 500.50m),
            ],
            mine.Lines);
        Assert.Equal(3500m + 750m + 1500m + 500.50m, mine.OtherBillsTotal);
    }

    private async Task<(Guid UserId, Guid MemberId)> AddBobAsync()
    {
        var bobId = Guid.NewGuid();
        await new ProfileService(_profiles).SubmitAsync(bobId, new SubmitProfileRequest(
            "Bob", "+8801711111111", "Dhaka", "Guardian", "+8801722222222", "Emergency", "+8801733333333", null));
        var mess = await _messService.GetDetailsAsync(_managerId, _messId);
        var application = await _messService.ApplyAsync(bobId, new ApplyToJoinRequest(mess.JoinCode!, null));
        await _messService.ApproveAsync(_managerId, _messId, application.MemberId, new MembershipDecisionRequest(null));
        await _messService.ActivateAsync(_managerId, _messId, application.MemberId);
        return (bobId, application.MemberId);
    }

    [Fact]
    public async Task ThreeMembers_EachSeesAThirdOfEveryBill_AndSharesAddUpToTheBill()
    {
        await SetUpAsync();
        var (bobId, _) = await AddBobAsync();
        await RecordAsync(BillCategory.Electricity, 1500);
        await RecordAsync(BillCategory.Gas, 1000);

        var manager = await _billService.GetMineAsync(_managerId, _messId, 2026, 11);
        var alice = await _billService.GetMineAsync(_aliceId, _messId, 2026, 11);
        var bob = await _billService.GetMineAsync(bobId, _messId, 2026, 11);

        Assert.All([manager, alice, bob], m => Assert.Equal(3, m.ResidentCount));
        Assert.All([manager, alice, bob], m => Assert.Equal(500m, m.Lines.Single(l => l.Category == BillCategory.Electricity).MyShare));

        // 1000 ÷ 3: the leftover paisa goes to the first resident (the Manager).
        Assert.Equal(333.34m, manager.Lines.Single(l => l.Category == BillCategory.Gas).MyShare);
        Assert.Equal(333.33m, alice.Lines.Single(l => l.Category == BillCategory.Gas).MyShare);
        Assert.Equal(333.33m, bob.Lines.Single(l => l.Category == BillCategory.Gas).MyShare);
        Assert.Equal(2500m, manager.OtherBillsTotal + alice.OtherBillsTotal + bob.OtherBillsTotal);
    }

    [Fact]
    public async Task Manager_SeesEveryMembersRentAndShares()
    {
        await SetUpAsync();
        var (_, bobMemberId) = await AddBobAsync();
        await _messService.SetRentAsync(_managerId, _messId, _aliceMemberId, new SetRentRequest(3500));
        await RecordAsync(BillCategory.Electricity, 1500);

        var rows = await _billService.GetMembersAsync(_managerId, _messId, 2026, 11);

        Assert.Equal(3, rows.Count);
        var aliceRow = rows.Single(r => r.MemberId == _aliceMemberId);
        Assert.Equal((3500m, 4000m), (aliceRow.Rent, aliceRow.Total));
        Assert.Equal(new MemberBillShare(BillCategory.Electricity, 500m), Assert.Single(aliceRow.Shares));
        Assert.Equal(500m, rows.Single(r => r.MemberId == bobMemberId).Total);
    }

    [Fact]
    public async Task Member_CannotSeeEveryMembersBills()
    {
        await SetUpAsync();

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _billService.GetMembersAsync(_aliceId, _messId, 2026, 11));
    }

    [Fact]
    public async Task MyBills_ForAMonthBeforeMovingIn_HaveNoRentOrShare()
    {
        await SetUpAsync();
        await _messService.SetRentAsync(_managerId, _messId, _aliceMemberId, new SetRentRequest(3500));

        var mine = await _billService.GetMineAsync(_aliceId, _messId, 2026, 10);

        Assert.Equal((0, 0m, 0m), (mine.ResidentCount, mine.Rent, mine.OtherBillsTotal));
        Assert.Empty(mine.Lines);
    }
}
