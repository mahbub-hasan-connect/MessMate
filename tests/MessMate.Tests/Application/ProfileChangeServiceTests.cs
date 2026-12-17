using MessMate.Application.Common.Exceptions;
using MessMate.Application.Features.Messes;
using MessMate.Application.Features.Profiles;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Tests.Application.Fakes;

namespace MessMate.Tests.Application;

/// <summary>A member's profile changes wait for the Manager; the Manager's own apply at once.</summary>
public sealed class ProfileChangeServiceTests
{
    private readonly FixedTimeProvider _clock = new(new DateTime(2026, 11, 20, 9, 0, 0));
    private readonly FakeMessRepository _messes = new();
    private readonly FakeMemberProfileRepository _profiles = new();
    private readonly MessService _messService;
    private readonly ProfileChangeService _service;

    private readonly Guid _managerId = Guid.NewGuid();
    private readonly Guid _aliceId = Guid.NewGuid();
    private Guid _messId;

    public ProfileChangeServiceTests()
    {
        _messService = new MessService(_messes, _profiles, _clock);
        _service = new ProfileChangeService(_messes, _profiles, _clock);
    }

    private static SubmitProfileRequest Profile(string name, string phone = "+8801711111111") =>
        new(name, phone, "Dhaka", "Guardian", "+8801722222222", "Emergency", "+8801733333333", null);

    private async Task SetUpAsync()
    {
        await new ProfileService(_profiles).SubmitAsync(_managerId, Profile("Manager"));
        await new ProfileService(_profiles).SubmitAsync(_aliceId, Profile("Alice"));
        var mess = await _messService.CreateAsync(_managerId, new CreateMessRequest("Green View Mess"));
        _messId = mess.MessId;
        await _messService.JoinAsync(_aliceId, new JoinMessRequest(mess.JoinCode!, 1));
    }

    [Fact]
    public async Task MemberChange_WaitsForTheManager_AndTheProfileStaysTheSame()
    {
        await SetUpAsync();

        var result = await _service.RequestAsync(_aliceId, _messId, Profile("Alice", "+8801799999999"));

        Assert.False(result.Applied);
        Assert.Equal("+8801799999999", result.PendingChange!.Requested.Phone);
        var mine = await _service.GetMineAsync(_aliceId, _messId);
        Assert.Equal("+8801711111111", mine.Profile!.Phone);
        Assert.NotNull(mine.PendingChange);
    }

    [Fact]
    public async Task SecondRequest_ReplacesTheFirst()
    {
        await SetUpAsync();

        await _service.RequestAsync(_aliceId, _messId, Profile("Alice", "+8801799999999"));
        await _service.RequestAsync(_aliceId, _messId, Profile("Alice Rahman"));

        var pending = Assert.Single(await _service.ListPendingAsync(_managerId, _messId));
        Assert.Equal("Alice Rahman", pending.Requested.FullName);
        Assert.Equal("Alice", pending.Current!.FullName);
    }

    [Fact]
    public async Task Approve_UpdatesTheProfile_Reject_LeavesIt()
    {
        await SetUpAsync();
        var first = (await _service.RequestAsync(_aliceId, _messId, Profile("Alice Rahman"))).PendingChange!;

        var approved = await _service.DecideAsync(_managerId, _messId, first.RequestId, approve: true);

        Assert.Equal(ProfileChangeStatus.Approved, approved.Status);
        Assert.Equal("Alice Rahman", (await _service.GetMineAsync(_aliceId, _messId)).Profile!.FullName);

        var second = (await _service.RequestAsync(_aliceId, _messId, Profile("Someone Else"))).PendingChange!;
        await _service.DecideAsync(_managerId, _messId, second.RequestId, approve: false);

        var mine = await _service.GetMineAsync(_aliceId, _messId);
        Assert.Equal("Alice Rahman", mine.Profile!.FullName);
        Assert.Null(mine.PendingChange);
        await Assert.ThrowsAsync<DomainException>(() => _service.DecideAsync(_managerId, _messId, second.RequestId, approve: true));
    }

    [Fact]
    public async Task ManagersOwnChange_IsAppliedAtOnce()
    {
        await SetUpAsync();

        var result = await _service.RequestAsync(_managerId, _messId, Profile("Manager Karim"));

        Assert.True(result.Applied);
        Assert.Equal("Manager Karim", result.Profile!.FullName);
        Assert.Empty(await _service.ListPendingAsync(_managerId, _messId));
    }

    [Fact]
    public async Task OnlyTheManager_SeesAndDecidesRequests()
    {
        await SetUpAsync();
        var change = (await _service.RequestAsync(_aliceId, _messId, Profile("Alice Rahman"))).PendingChange!;

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _service.ListPendingAsync(_aliceId, _messId));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _service.DecideAsync(_aliceId, _messId, change.RequestId, approve: true));
    }

    [Fact]
    public async Task InvalidChange_IsRejectedUpFront()
    {
        await SetUpAsync();

        await Assert.ThrowsAsync<DomainException>(() => _service.RequestAsync(_aliceId, _messId, Profile("Alice", "not a phone")));
    }
}
