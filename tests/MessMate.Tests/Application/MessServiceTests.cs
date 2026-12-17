using MessMate.Application.Common.Exceptions;
using MessMate.Application.Features.Messes;
using MessMate.Application.Features.Profiles;
using MessMate.Domain.Common;
using MessMate.Domain.Enums;
using MessMate.Tests.Application.Fakes;

namespace MessMate.Tests.Application;

/// <summary>
/// Tests the join → review → move-in flow and its permission checks
/// (FR-REG-04 to FR-REG-09, FR-PERM-01), using in-memory fakes instead of a database.
/// </summary>
public sealed class MessServiceTests
{
    private readonly FakeMessRepository _messes = new();
    private readonly FakeMemberProfileRepository _profiles = new();
    private readonly MessService _service;
    private readonly Guid _managerId = Guid.NewGuid();
    private readonly Guid _applicantId = Guid.NewGuid();

    public MessServiceTests()
    {
        _service = new MessService(_messes, _profiles, TimeProvider.System);
    }

    /// <summary>Creates a mess (it starts with the default rules, version 1) and returns its id and join code.</summary>
    private async Task<(Guid MessId, string JoinCode)> CreateMessWithRulesAsync()
    {
        var mess = await _service.CreateAsync(_managerId, new CreateMessRequest("Green View Mess"));
        return (mess.MessId, mess.JoinCode!);
    }

    private Task SubmitProfileAsync(Guid userId, string name) =>
        new ProfileService(_profiles).SubmitAsync(userId, new SubmitProfileRequest(
            name, "+8801711111111", "Dhaka", "Guardian", "+8801722222222", "Emergency", "+8801733333333", "BUET"));

    private async Task<Guid> JoinAsAliceAsync(string joinCode)
    {
        await SubmitProfileAsync(_applicantId, "Alice");
        return (await _service.JoinAsync(_applicantId, new JoinMessRequest(joinCode, 1))).MemberId;
    }

    [Fact]
    public async Task CreateAsync_CreatorBecomesManager_AndSeesJoinCode()
    {
        var mess = await _service.CreateAsync(_managerId, new CreateMessRequest("Green View Mess"));

        Assert.Equal(MemberRole.Manager, mess.MyRole);
        Assert.NotNull(mess.JoinCode);
    }

    [Fact]
    public async Task CreateAsync_StartsWithTheDefaultResidentRules()
    {
        var mess = await _service.CreateAsync(_managerId, new CreateMessRequest("Green View Mess"));

        Assert.Equal(1, mess.CurrentRules?.Version);
        Assert.Equal(DefaultMessRules.Content, mess.CurrentRules?.Content);
    }

    [Fact]
    public async Task PublishRulesAsync_ByNonManager_IsForbidden()
    {
        var (messId, _) = await CreateMessWithRulesAsync();

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => _service.PublishRulesAsync(_applicantId, messId, new PublishRulesRequest("New rules")));
    }

    [Fact]
    public async Task PreviewByJoinCodeAsync_IsCaseInsensitive_AndShowsCurrentRules()
    {
        var (_, joinCode) = await CreateMessWithRulesAsync();

        var preview = await _service.PreviewByJoinCodeAsync(joinCode.ToLowerInvariant());

        Assert.Equal(1, preview.CurrentRules?.Version);
    }

    [Fact]
    public async Task PreviewByJoinCodeAsync_UnknownCode_IsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.PreviewByJoinCodeAsync("ZZZZZZZZ"));
    }

    [Fact]
    public async Task JoinAsync_WithoutProfile_Throws()
    {
        var (_, joinCode) = await CreateMessWithRulesAsync();

        await Assert.ThrowsAsync<DomainException>(
            () => _service.JoinAsync(_applicantId, new JoinMessRequest(joinCode, 1)));
    }

    [Fact]
    public async Task JoinAsync_WithoutAcceptingTheCurrentRules_Throws()
    {
        var (_, joinCode) = await CreateMessWithRulesAsync();
        await SubmitProfileAsync(_applicantId, "Alice");

        await Assert.ThrowsAsync<DomainException>(
            () => _service.JoinAsync(_applicantId, new JoinMessRequest(joinCode, null)));
        await Assert.ThrowsAsync<DomainException>(
            () => _service.JoinAsync(_applicantId, new JoinMessRequest(joinCode, 99)));
    }

    [Fact]
    public async Task JoinAsync_MakesThePersonAnActiveMemberAtOnce()
    {
        var (messId, joinCode) = await CreateMessWithRulesAsync();

        await JoinAsAliceAsync(joinCode);

        var members = await _service.GetMembersAsync(_applicantId, messId);
        Assert.Equal(2, members.Count);
        Assert.Equal(MemberRole.Manager, members[0].Role);
        Assert.Equal("Alice", members[1].FullName);
        Assert.NotNull(members[1].JoinedAtUtc);
    }

    [Fact]
    public async Task ChangedRules_MustBeAcceptedAgain_ByExistingMembers()
    {
        var (messId, joinCode) = await CreateMessWithRulesAsync();
        await JoinAsAliceAsync(joinCode);
        Assert.True((await _service.GetDetailsAsync(_applicantId, messId)).HasAcceptedCurrentRules);

        await _service.PublishRulesAsync(_managerId, messId, new PublishRulesRequest("No guests after 10pm."));
        Assert.False((await _service.GetDetailsAsync(_applicantId, messId)).HasAcceptedCurrentRules);

        var details = await _service.AcceptCurrentRulesAsync(_applicantId, messId);
        Assert.True(details.HasAcceptedCurrentRules);
        Assert.Equal(2, details.CurrentRules?.Version);
    }

    [Fact]
    public async Task RemoveMember_ByManager_MarksThemLeft_ButMembersCannotRemove()
    {
        var (messId, joinCode) = await CreateMessWithRulesAsync();
        var aliceMemberId = await JoinAsAliceAsync(joinCode);
        var managerMemberId = (await _service.GetDetailsAsync(_managerId, messId)).MyMemberId;

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => _service.RemoveMemberAsync(_applicantId, messId, managerMemberId));

        var removed = await _service.RemoveMemberAsync(_managerId, messId, aliceMemberId);

        Assert.Equal(MembershipStatus.Left, removed.Status);
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _service.GetDetailsAsync(_applicantId, messId));
    }

    [Fact]
    public async Task RegenerateJoinCode_OldCodeStopsWorking()
    {
        var (messId, oldCode) = await CreateMessWithRulesAsync();

        var details = await _service.RegenerateJoinCodeAsync(_managerId, messId);

        Assert.NotEqual(oldCode, details.JoinCode);
        await Assert.ThrowsAsync<NotFoundException>(() => _service.PreviewByJoinCodeAsync(oldCode));
    }

    [Fact]
    public async Task GetDetailsAsync_Outsider_IsForbidden()
    {
        var (messId, _) = await CreateMessWithRulesAsync();

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _service.GetDetailsAsync(_applicantId, messId));
    }

    [Fact]
    public async Task GetDetailsAsync_RegularMember_DoesNotSeeJoinCode()
    {
        var (messId, joinCode) = await CreateMessWithRulesAsync();
        await JoinAsAliceAsync(joinCode);

        var details = await _service.GetDetailsAsync(_applicantId, messId);

        Assert.Null(details.JoinCode);
        Assert.Equal(MemberRole.Member, details.MyRole);
    }

    [Fact]
    public async Task MemberDetails_ShowTheRegistrationInfo_ToTheManagerOnly()
    {
        var (messId, joinCode) = await CreateMessWithRulesAsync();
        var aliceMemberId = await JoinAsAliceAsync(joinCode);

        var details = await _service.GetMemberDetailsAsync(_managerId, messId, aliceMemberId);

        Assert.Equal(("Alice", "Dhaka", "Guardian"), (details.Profile?.FullName, details.Profile?.HomeAddress, details.Profile?.GuardianName));
        Assert.Equal(1, details.AcceptedRulesVersion);
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _service.GetMemberDetailsAsync(_applicantId, messId, aliceMemberId));
    }
}
