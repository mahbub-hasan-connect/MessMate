using MessMate.Application.Common.Exceptions;
using MessMate.Application.Features.Bazar;
using MessMate.Application.Features.Bills;
using MessMate.Application.Features.Deposits;
using MessMate.Application.Features.Meals;
using MessMate.Application.Features.Messes;
using MessMate.Application.Features.Profiles;
using MessMate.Domain.Common;
using MessMate.Domain.Enums;
using MessMate.Tests.Application.Fakes;

namespace MessMate.Tests.Application;

/// <summary>
/// Co-hosts help the Manager with bazar and meals only. The clock is 23 Nov 2026, 15:00
/// Bangladesh time; the Manager, Alice (co-host) and Bob moved in on 20 Nov.
/// </summary>
public sealed class CoHostTests
{
    private static readonly DateOnly Today = new(2026, 11, 23);

    private readonly FixedTimeProvider _clock = new(new DateTime(2026, 11, 20, 9, 0, 0));
    private readonly FakeMessRepository _messes = new();
    private readonly FakeMemberProfileRepository _profiles = new();
    private readonly FakeMonthRepository _months = new();
    private readonly FakeMealRepository _meals = new();
    private readonly FakeEditPermissionRepository _permissions = new();
    private readonly FakeBazarRepository _bazar = new();
    private readonly FakeCatalogRepository _catalog = new();
    private readonly FakeDepositRepository _deposits = new();
    private readonly FakeBillRepository _bills = new();
    private readonly FakeAuditLogRepository _audit = new();

    private readonly MessService _messService;
    private readonly MealService _mealService;
    private readonly BazarService _bazarService;

    private readonly Guid _managerId = Guid.NewGuid();
    private readonly Guid _aliceId = Guid.NewGuid();
    private readonly Guid _bobId = Guid.NewGuid();
    private Guid _messId;
    private Guid _aliceMemberId;
    private Guid _bobMemberId;

    public CoHostTests()
    {
        _messService = new MessService(_messes, _profiles, _clock);
        _mealService = new MealService(_messes, _months, _meals, _permissions, _audit, _profiles, _clock);
        _bazarService = new BazarService(_messes, _months, _bazar, _catalog, _permissions, _audit, _profiles, _clock);
    }

    private async Task SetUpAsync(bool aliceIsCoHost = true)
    {
        foreach (var (id, name) in new[] { (_managerId, "Manager"), (_aliceId, "Alice"), (_bobId, "Bob") })
        {
            await new ProfileService(_profiles).SubmitAsync(id, new SubmitProfileRequest(
                name, "01711111111", "Dhaka", "Guardian", "01722222222", "Emergency", "01733333333", "Dhaka University"));
        }

        var mess = await _messService.CreateAsync(_managerId, new CreateMessRequest("Green View Mess"));
        _messId = mess.MessId;
        _aliceMemberId = (await _messService.JoinAsync(_aliceId, new JoinMessRequest(mess.JoinCode!, 1))).MemberId;
        _bobMemberId = (await _messService.JoinAsync(_bobId, new JoinMessRequest(mess.JoinCode!, 1))).MemberId;

        if (aliceIsCoHost)
        {
            await _messService.SetCoHostAsync(_managerId, _messId, _aliceMemberId, new SetCoHostRequest(true));
        }

        _clock.SetLocal(new DateTime(2026, 11, 23, 15, 0, 0));
    }

    private Task<BazarEntryResponse> BazarForBobAsync(Guid callerId) =>
        _bazarService.CreateAsync(callerId, _messId, new CreateBazarRequest(
            _bobMemberId, Today, null, [new BazarLineRequest(null, "Rice", ItemCategory.Grocery, 5, MeasureUnit.Kg, null, 400)]));

    [Fact]
    public async Task Manager_CanNameSeveralCoHosts_AndMembersSeeWhoTheyAre()
    {
        await SetUpAsync();
        await _messService.SetCoHostAsync(_managerId, _messId, _bobMemberId, new SetCoHostRequest(true));

        var members = await _messService.GetMembersAsync(_bobId, _messId);

        Assert.Equal(2, members.Count(m => m.IsCoHost));
        Assert.True((await _messService.GetDetailsAsync(_aliceId, _messId)).IsCoHost);
    }

    [Fact]
    public async Task OnlyTheManager_CanNameCoHosts_AndTheManagerCannotBeOne()
    {
        await SetUpAsync();
        var managerMemberId = (await _messService.GetDetailsAsync(_managerId, _messId)).MyMemberId;

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => _messService.SetCoHostAsync(_aliceId, _messId, _bobMemberId, new SetCoHostRequest(true)));
        await Assert.ThrowsAsync<DomainException>(
            () => _messService.SetCoHostAsync(_managerId, _messId, managerMemberId, new SetCoHostRequest(true)));
    }

    [Fact]
    public async Task CoHost_ChangesAnotherMembersMeals_ForAPastDay()
    {
        await SetUpAsync();

        await _mealService.SetDayAsync(_aliceId, _messId, new SetDayMealsRequest(Today.AddDays(-1), [new DayMealEntry(_bobMemberId, 3)]));

        var board = await _mealService.GetBoardAsync(_bobId, _messId, 2026, 11);
        Assert.Equal(3, board.Members.Single(m => m.MemberId == _bobMemberId).Days.Single(d => d.Date == Today.AddDays(-1)).Count);
    }

    [Fact]
    public async Task CoHost_StillCannotAddMealsBeforeTheMemberJoined()
    {
        await SetUpAsync();

        await Assert.ThrowsAsync<DomainException>(() => _mealService.SetDayAsync(
            _aliceId, _messId, new SetDayMealsRequest(new DateOnly(2026, 11, 19), [new DayMealEntry(_bobMemberId, 2)])));
    }

    [Fact]
    public async Task CoHost_ApprovesAndRejectsSomeoneElsesBazar()
    {
        await SetUpAsync();

        var entry = await BazarForBobAsync(_aliceId);
        Assert.Equal(BazarStatus.Pending, entry.Status);

        var approved = await _bazarService.ApproveAsync(_aliceId, _messId, entry.EntryId);
        Assert.Equal(BazarStatus.Approved, approved.Status);

        var second = await BazarForBobAsync(_managerId);
        var rejected = await _bazarService.RejectAsync(_aliceId, _messId, second.EntryId, new BazarDecisionRequest("Receipt missing"));
        Assert.Equal(BazarStatus.Rejected, rejected.Status);
        Assert.Equal("Receipt missing", rejected.DecisionNote);
    }

    [Fact]
    public async Task CoHost_CannotDecideOnTheirOwnBazar_AndAPlainMemberCannotDecideAtAll()
    {
        await SetUpAsync();
        var own = await _bazarService.CreateAsync(_aliceId, _messId, new CreateBazarRequest(
            _aliceMemberId, Today, null, [new BazarLineRequest(null, "Rice", ItemCategory.Grocery, 5, MeasureUnit.Kg, null, 400)]));
        var bobs = await BazarForBobAsync(_aliceId);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _bazarService.ApproveAsync(_aliceId, _messId, own.EntryId));
        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => _bazarService.RejectAsync(_aliceId, _messId, own.EntryId, new BazarDecisionRequest("No")));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _bazarService.ApproveAsync(_bobId, _messId, bobs.EntryId));

        // The Manager still decides on the co-host's own bazar.
        Assert.Equal(BazarStatus.Approved, (await _bazarService.ApproveAsync(_managerId, _messId, own.EntryId)).Status);
    }

    [Fact]
    public async Task PlainMember_CannotDoWhatACoHostCan()
    {
        await SetUpAsync(aliceIsCoHost: false);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => BazarForBobAsync(_aliceId));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _mealService.SetDayAsync(
            _aliceId, _messId, new SetDayMealsRequest(Today, [new DayMealEntry(_bobMemberId, 3)])));
    }

    [Fact]
    public async Task CoHost_HasNoOtherManagerRights()
    {
        await SetUpAsync();
        var deposits = new DepositService(_messes, _months, _deposits, _audit, _profiles, _clock);
        var bills = new BillService(_messes, _months, _bills, _mealService, _audit, _profiles, _clock);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => deposits.RecordAsync(
            _aliceId, _messId, new RecordDepositRequest(_bobMemberId, 500, Today, null)));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => bills.RecordAsync(
            _aliceId, _messId, new RecordBillRequest(BillCategory.Gas, 1000, Today, null)));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _messService.RemoveMemberAsync(_aliceId, _messId, _bobMemberId));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _messService.RegenerateJoinCodeAsync(_aliceId, _messId));
    }

    [Fact]
    public async Task RemovedCoHost_LosesTheRights()
    {
        await SetUpAsync();
        await _messService.SetCoHostAsync(_managerId, _messId, _aliceMemberId, new SetCoHostRequest(false));

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => BazarForBobAsync(_aliceId));
    }
}
