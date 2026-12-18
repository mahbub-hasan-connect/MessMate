using MessMate.Application.Common.Exceptions;
using MessMate.Application.Features.Audit;
using MessMate.Application.Features.Meals;
using MessMate.Application.Features.Messes;
using MessMate.Application.Features.Permissions;
using MessMate.Application.Features.Profiles;
using MessMate.Domain.Common;
using MessMate.Domain.Enums;
using MessMate.Tests.Application.Fakes;

namespace MessMate.Tests.Application;

/// <summary>
/// Meal on/off, cut-off, Manager edits, edit permissions, the meal board and the audit log
/// (FR-MEAL-01 to 05, FR-PERM-02 to 04, FR-SYS-01). The clock starts at
/// 23 Nov 2026, 15:00 Bangladesh time; the cut-off is the default 22:00 the night before.
/// </summary>
public sealed class MealServiceTests
{
    private static readonly DateOnly Today = new(2026, 11, 23);
    private static readonly DateOnly Tomorrow = Today.AddDays(1);

    private readonly FixedTimeProvider _clock = new(new DateTime(2026, 11, 23, 15, 0, 0));
    private readonly FakeMessRepository _messes = new();
    private readonly FakeMemberProfileRepository _profiles = new();
    private readonly FakeMonthRepository _months = new();
    private readonly FakeMealRepository _meals = new();
    private readonly FakeEditPermissionRepository _permissions = new();
    private readonly FakeAuditLogRepository _audit = new();

    private readonly MessService _messService;
    private readonly MealService _mealService;
    private readonly PermissionService _permissionService;

    private readonly Guid _managerId = Guid.NewGuid();
    private readonly Guid _aliceId = Guid.NewGuid();
    private Guid _messId;
    private Guid _aliceMemberId;
    private Guid _managerMemberId;

    public MealServiceTests()
    {
        _messService = new MessService(_messes, _profiles, _clock);
        _mealService = new MealService(_messes, _months, _meals, _permissions, _audit, _profiles, _clock);
        _permissionService = new PermissionService(_messes, _permissions, _audit, _profiles, _clock);
    }

    /// <summary>A mess with its Manager and one active member, Alice, both moved in today.</summary>
    private async Task SetUpMessAsync()
    {
        await SubmitProfileAsync(_managerId, "Manager");
        await SubmitProfileAsync(_aliceId, "Alice");

        var mess = await _messService.CreateAsync(_managerId, new CreateMessRequest("Green View Mess"));
        _messId = mess.MessId;

        var application = await _messService.JoinAsync(_aliceId, new JoinMessRequest(mess.JoinCode!, 1));
        _aliceMemberId = application.MemberId;

        var members = await _messService.GetMembersAsync(_managerId, _messId);
        _managerMemberId = members.Single(m => m.Role == MemberRole.Manager).MemberId;
    }

    private Task SubmitProfileAsync(Guid userId, string name) =>
        new ProfileService(_profiles).SubmitAsync(userId, new SubmitProfileRequest(
            name, "01711111111", "Dhaka", "Guardian", "01722222222", "Emergency", "01733333333", "Dhaka University"));

    private static SetMealsRequest Meals(DateOnly from, DateOnly to, int count, Guid? memberId = null) =>
        new(memberId, from, to, count);

    private static SetMealsRequest Off(DateOnly from, DateOnly to, Guid? memberId = null) =>
        Meals(from, to, 0, memberId);

    private Task SetAutoMealsAsync(int autoMealsPerDay) =>
        _messService.UpdateSettingsAsync(
            _managerId, _messId, new UpdateMessSettingsRequest(new TimeOnly(22, 0), 6, 0, autoMealsPerDay));

    private async Task<DayMealsResponse> DayAsync(Guid memberId, DateOnly date)
    {
        var board = await _mealService.GetBoardAsync(_managerId, _messId, date.Year, date.Month);
        return board.Members.Single(m => m.MemberId == memberId).Days.Single(d => d.Date == date);
    }

    private async Task<decimal> DayTotalAsync(Guid memberId, DateOnly date) => (await DayAsync(memberId, date)).Count;

    // ------------------------------------------------------------------ Self-service and cut-off

    [Fact]
    public async Task MemberSetsTomorrow_BeforeCutoff_Succeeds()
    {
        await SetUpMessAsync();

        await _mealService.SetMealsAsync(_aliceId, _messId, Meals(Tomorrow, Tomorrow, 3));

        Assert.Equal(3, await DayTotalAsync(_aliceMemberId, Tomorrow));
    }

    [Fact]
    public async Task MemberTurnsOffTomorrow_AfterCutoff_IsForbidden()
    {
        await SetUpMessAsync();
        _clock.SetLocal(new DateTime(2026, 11, 23, 22, 30, 0)); // US-03: 10:30 pm is too late

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => _mealService.SetMealsAsync(_aliceId, _messId, Off(Tomorrow, Tomorrow)));
    }

    [Fact]
    public async Task MemberChangesToday_IsForbidden_BecauseDeadlineWasLastNight()
    {
        await SetUpMessAsync();

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => _mealService.SetMealsAsync(_aliceId, _messId, Off(Today, Today)));
    }

    [Fact]
    public async Task MemberChangesAnotherMember_IsForbidden()
    {
        await SetUpMessAsync();

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => _mealService.SetMealsAsync(_aliceId, _messId, Off(Tomorrow, Tomorrow, _managerMemberId)));
    }

    [Fact]
    public async Task ManagerChangesMembersMealsToday_Succeeds()
    {
        await SetUpMessAsync();

        await _mealService.SetMealsAsync(_managerId, _messId, Meals(Today, Today, 2, _aliceMemberId));

        Assert.Equal(2, await DayTotalAsync(_aliceMemberId, Today));
    }

    [Fact]
    public async Task EarlierCutoffSetting_IsRespected()
    {
        await SetUpMessAsync();
        await _messService.UpdateSettingsAsync(
            _managerId, _messId, new UpdateMessSettingsRequest(new TimeOnly(20, 0), 6, 0, 0));
        _clock.SetLocal(new DateTime(2026, 11, 23, 21, 0, 0));

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => _mealService.SetMealsAsync(_aliceId, _messId, Off(Tomorrow, Tomorrow)));
    }

    // ------------------------------------------------------------------ Validation

    [Theory]
    [InlineData(-1)]
    [InlineData(11)]
    public async Task CountOutOfRange_Throws(int count)
    {
        await SetUpMessAsync();

        await Assert.ThrowsAsync<DomainException>(
            () => _mealService.SetMealsAsync(_aliceId, _messId, Meals(Tomorrow, Tomorrow, count)));
    }

    [Fact]
    public async Task AutoMealsOutOfRange_Throws()
    {
        await SetUpMessAsync();

        await Assert.ThrowsAsync<DomainException>(() => SetAutoMealsAsync(11));
    }

    [Fact]
    public async Task OnlyTheManager_CanSetTheAutoCount()
    {
        await SetUpMessAsync();

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _messService.UpdateSettingsAsync(
            _aliceId, _messId, new UpdateMessSettingsRequest(new TimeOnly(22, 0), 6, 0, 2)));
    }

    [Fact]
    public async Task RangeLongerThan31Days_Throws()
    {
        await SetUpMessAsync();

        await Assert.ThrowsAsync<DomainException>(
            () => _mealService.SetMealsAsync(_aliceId, _messId, Off(Tomorrow, Tomorrow.AddDays(31))));
    }

    [Fact]
    public async Task DaysBeforeMovingIn_Throw()
    {
        await SetUpMessAsync();

        await Assert.ThrowsAsync<DomainException>(
            () => _mealService.SetMealsAsync(_managerId, _messId, Off(Today.AddDays(-1), Today, _aliceMemberId)));
    }

    // ------------------------------------------------------------------ Daily entry sheet

    private async Task<Guid> AddBobAsync()
    {
        var bobId = Guid.NewGuid();
        await SubmitProfileAsync(bobId, "Bob");
        var mess = await _messService.GetDetailsAsync(_managerId, _messId);
        var application = await _messService.JoinAsync(bobId, new JoinMessRequest(mess.JoinCode!, 1));
        return application.MemberId;
    }

    private static SetDayMealsRequest Day(DateOnly date, params (Guid MemberId, decimal Count)[] rows) =>
        new(date, rows.Select(r => new DayMealEntry(r.MemberId, r.Count)).ToList());

    [Fact]
    public async Task Manager_SavesTheDayForThreeMembers_InOneGo()
    {
        await SetUpMessAsync();
        var bobMemberId = await AddBobAsync();

        var saved = await _mealService.SetDayAsync(
            _managerId, _messId, Day(Today, (_managerMemberId, 2), (_aliceMemberId, 3), (bobMemberId, 0)));

        Assert.Equal(3, saved.Count);
        Assert.Equal(2, await DayTotalAsync(_managerMemberId, Today));
        Assert.Equal(3, await DayTotalAsync(_aliceMemberId, Today));
        Assert.Equal(new DayMealsResponse(Today, 0, IsCustom: true), await DayAsync(bobMemberId, Today));
        Assert.Equal(3, _audit.Entries.Count(e => e.Action == "MealsChanged"));
    }

    [Fact]
    public async Task Manager_SavesHalfMeals_AndTheBoardAddsThemUp()
    {
        await SetUpMessAsync();

        await _mealService.SetDayAsync(
            _managerId, _messId, Day(Today, (_managerMemberId, 1.5m), (_aliceMemberId, 2.5m)));

        Assert.Equal(1.5m, await DayTotalAsync(_managerMemberId, Today));
        var board = await _mealService.GetBoardAsync(_managerId, _messId, Today.Year, Today.Month);
        Assert.Equal(4m, board.Members.Sum(m => m.Days.Single(d => d.Date == Today).Count));
    }

    [Fact]
    public async Task Member_SavesOwnRowBeforeCutoff()
    {
        await SetUpMessAsync();

        await _mealService.SetDayAsync(_aliceId, _messId, Day(Tomorrow, (_aliceMemberId, 2)));

        Assert.Equal(2, await DayTotalAsync(_aliceMemberId, Tomorrow));
    }

    [Fact]
    public async Task Member_CannotSetOthersRows_AndNothingIsSaved()
    {
        await SetUpMessAsync();

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _mealService.SetDayAsync(
            _aliceId, _messId, Day(Tomorrow, (_aliceMemberId, 2), (_managerMemberId, 2))));

        Assert.Equal(0, await DayTotalAsync(_aliceMemberId, Tomorrow));
        Assert.DoesNotContain(_audit.Entries, e => e.Action == "MealsChanged");
    }

    [Fact]
    public async Task DaySheet_InvalidCount_IsRejected()
    {
        await SetUpMessAsync();

        await Assert.ThrowsAsync<DomainException>(() => _mealService.SetDayAsync(
            _managerId, _messId, Day(Today, (_managerMemberId, 2), (_aliceMemberId, 11))));
        Assert.Equal(0, await DayTotalAsync(_managerMemberId, Today));
    }

    [Fact]
    public async Task DaySheet_SameMemberTwice_IsRejected()
    {
        await SetUpMessAsync();

        await Assert.ThrowsAsync<DomainException>(() => _mealService.SetDayAsync(
            _managerId, _messId, Day(Today, (_aliceMemberId, 2), (_aliceMemberId, 3))));
    }

    [Fact]
    public async Task DaySheet_DayBeforeMovingIn_IsRejected()
    {
        await SetUpMessAsync();

        await Assert.ThrowsAsync<DomainException>(() => _mealService.SetDayAsync(
            _managerId, _messId, Day(Today.AddDays(-1), (_aliceMemberId, 2))));
    }

    [Fact]
    public async Task DaySheet_ClosedMonth_IsRejected()
    {
        await SetUpMessAsync();
        await _mealService.SetDayAsync(_managerId, _messId, Day(Today, (_aliceMemberId, 2)));
        (await _months.FindAsync(_messId, 2026, 11))!.Close(0m, _clock.GetUtcNow().UtcDateTime);

        await Assert.ThrowsAsync<DomainException>(() => _mealService.SetDayAsync(
            _managerId, _messId, Day(Today, (_aliceMemberId, 3))));
    }

    // ------------------------------------------------------------------ Board

    [Fact]
    public async Task Board_AutoCountOff_CountsZeroForDaysWithoutEntry()
    {
        await SetUpMessAsync();

        var board = await _mealService.GetBoardAsync(_aliceId, _messId, 2026, 11);

        // 23–30 Nov for 2 members, nobody entered anything and the auto count is off (default).
        Assert.Equal(2, board.Members.Count);
        Assert.Equal(0, board.TotalMeals);
        Assert.All(board.Members.SelectMany(m => m.Days), d => Assert.Equal((0, false), (d.Count, d.IsCustom)));
        Assert.Equal("Manager", board.Members[0].FullName); // Manager listed first
    }

    [Fact]
    public async Task Board_AutoCountSet_CountsItForDaysWithoutEntry()
    {
        await SetUpMessAsync();
        await SetAutoMealsAsync(2);

        var board = await _mealService.GetBoardAsync(_aliceId, _messId, 2026, 11);

        // 23–30 Nov = 8 days × 2 meals for each of 2 members; up to today = 1 day × 2 each.
        Assert.Equal(32, board.TotalMeals);
        Assert.Equal(4, board.MealsToDate);
    }

    [Fact]
    public async Task CustomCount_OverridesAutoCount_EvenAfterAutoChanges()
    {
        await SetUpMessAsync();
        await SetAutoMealsAsync(2);

        await _mealService.SetMealsAsync(_aliceId, _messId, Meals(Tomorrow, Tomorrow, 3));
        await SetAutoMealsAsync(1);

        Assert.Equal(new DayMealsResponse(Tomorrow, 3, IsCustom: true), await DayAsync(_aliceMemberId, Tomorrow));
        Assert.Equal(
            new DayMealsResponse(Tomorrow.AddDays(1), 1, IsCustom: false),
            await DayAsync(_aliceMemberId, Tomorrow.AddDays(1)));
    }

    [Fact]
    public async Task Board_SpanningZeroRange_ReducesTotals()
    {
        await SetUpMessAsync();
        await SetAutoMealsAsync(3);

        await _mealService.SetMealsAsync(_aliceId, _messId, Off(Tomorrow, Tomorrow.AddDays(2)));
        var board = await _mealService.GetBoardAsync(_aliceId, _messId, 2026, 11);

        Assert.Equal(24 - 9, board.Members.Single(m => m.MemberId == _aliceMemberId).TotalMeals);
    }

    // ------------------------------------------------------------------ Audit

    [Fact]
    public async Task EveryChangedDay_IsAudited_UnchangedDaysAreNot()
    {
        await SetUpMessAsync();

        await _mealService.SetMealsAsync(_aliceId, _messId, Meals(Tomorrow, Tomorrow.AddDays(1), 2));
        await _mealService.SetMealsAsync(_aliceId, _messId, Meals(Tomorrow, Tomorrow.AddDays(1), 2)); // same again

        Assert.Equal(2, _audit.Entries.Count(e => e.Action == "MealsChanged"));
    }

    [Fact]
    public async Task AuditLog_IsManagerOnly()
    {
        await SetUpMessAsync();
        var audit = new AuditService(_messes, _audit, _profiles);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => audit.GetRecentAsync(_aliceId, _messId, 50));
    }

    // ------------------------------------------------------------------ Edit permissions

    [Fact]
    public async Task GrantedMealsPermission_LetsMemberEditPastDays_UntilRevoked()
    {
        await SetUpMessAsync();
        var request = await _permissionService.RequestAsync(
            _aliceId, _messId, new RequestPermissionRequest(PermissionArea.Meals, "Fix today's count"));
        await _permissionService.GrantAsync(_managerId, _messId, request.PermissionId, new GrantPermissionRequest(null));

        await _mealService.SetMealsAsync(_aliceId, _messId, Meals(Today, Today, 1, _managerMemberId));
        Assert.Equal(1, await DayTotalAsync(_managerMemberId, Today));

        await _permissionService.RevokeAsync(_managerId, _messId, request.PermissionId);
        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => _mealService.SetMealsAsync(_aliceId, _messId, Off(Today, Today)));
    }

    [Fact]
    public async Task ExpiredPermission_NoLongerWorks()
    {
        await SetUpMessAsync();
        var request = await _permissionService.RequestAsync(
            _aliceId, _messId, new RequestPermissionRequest(PermissionArea.Meals, "One hour fix"));
        await _permissionService.GrantAsync(
            _managerId, _messId, request.PermissionId,
            new GrantPermissionRequest(_clock.GetUtcNow().UtcDateTime.AddHours(1)));

        _clock.SetLocal(new DateTime(2026, 11, 23, 17, 0, 0)); // two hours later

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => _mealService.SetMealsAsync(_aliceId, _messId, Off(Today, Today)));
    }

    [Fact]
    public async Task DuplicateOpenRequest_Throws()
    {
        await SetUpMessAsync();
        await _permissionService.RequestAsync(_aliceId, _messId, new RequestPermissionRequest(PermissionArea.Meals, "First"));

        await Assert.ThrowsAsync<DomainException>(() => _permissionService.RequestAsync(
            _aliceId, _messId, new RequestPermissionRequest(PermissionArea.Meals, "Second")));
    }

    [Fact]
    public async Task MemberCannotGrantPermissions()
    {
        await SetUpMessAsync();
        var request = await _permissionService.RequestAsync(
            _aliceId, _messId, new RequestPermissionRequest(PermissionArea.Meals, "Please"));

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _permissionService.GrantAsync(
            _aliceId, _messId, request.PermissionId, new GrantPermissionRequest(null)));
    }

    [Fact]
    public async Task PermissionSteps_AreAudited()
    {
        await SetUpMessAsync();
        var request = await _permissionService.RequestAsync(
            _aliceId, _messId, new RequestPermissionRequest(PermissionArea.Meals, "Please"));
        await _permissionService.RejectAsync(_managerId, _messId, request.PermissionId, new RejectPermissionRequest("Not needed"));

        Assert.Contains("PermissionRequested", _audit.Entries.Select(e => e.Action));
        Assert.Contains("PermissionRejected", _audit.Entries.Select(e => e.Action));
    }
}
