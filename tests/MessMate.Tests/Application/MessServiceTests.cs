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

    /// <summary>Creates a mess with rules v1 and returns its id and join code.</summary>
    private async Task<(Guid MessId, string JoinCode)> CreateMessWithRulesAsync()
    {
        var mess = await _service.CreateAsync(_managerId, new CreateMessRequest("Green View Mess"));
        await _service.PublishRulesAsync(_managerId, mess.MessId, new PublishRulesRequest("No guests after 10pm."));
        return (mess.MessId, mess.JoinCode!);
    }

    private Task SubmitProfileAsync(Guid userId, string name) =>
        new ProfileService(_profiles).SubmitAsync(userId, new SubmitProfileRequest(
            name, "+8801711111111", "Dhaka", "Guardian", "+8801722222222", "Emergency", "+8801733333333", "BUET"));

    [Fact]
    public async Task CreateAsync_CreatorBecomesManager_AndSeesJoinCode()
    {
        var mess = await _service.CreateAsync(_managerId, new CreateMessRequest("Green View Mess"));

        Assert.Equal(MemberRole.Manager, mess.MyRole);
        Assert.NotNull(mess.JoinCode);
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
    public async Task ApplyAsync_WithoutProfile_Throws()
    {
        var (_, joinCode) = await CreateMessWithRulesAsync();

        await Assert.ThrowsAsync<DomainException>(
            () => _service.ApplyAsync(_applicantId, new ApplyToJoinRequest(joinCode, 1)));
    }

    [Fact]
    public async Task ApplyAsync_WithOutdatedRulesVersion_Throws()
    {
        var (_, joinCode) = await CreateMessWithRulesAsync();
        await SubmitProfileAsync(_applicantId, "Alice");

        await Assert.ThrowsAsync<DomainException>(
            () => _service.ApplyAsync(_applicantId, new ApplyToJoinRequest(joinCode, 99)));
    }

    [Fact]
    public async Task FullFlow_ApplyApproveActivate_MakesApplicantAnActiveMember()
    {
        var (messId, joinCode) = await CreateMessWithRulesAsync();
        await SubmitProfileAsync(_applicantId, "Alice");

        var application = await _service.ApplyAsync(_applicantId, new ApplyToJoinRequest(joinCode, 1));
        Assert.Equal(MembershipStatus.Pending, application.Status);

        var applications = await _service.GetApplicationsAsync(_managerId, messId);
        Assert.Equal("Alice", Assert.Single(applications).Profile?.FullName);

        await _service.ApproveAsync(_managerId, messId, application.MemberId, new MembershipDecisionRequest("Welcome"));
        var activated = await _service.ActivateAsync(_managerId, messId, application.MemberId);
        Assert.Equal(MembershipStatus.Active, activated.Status);

        var members = await _service.GetMembersAsync(_applicantId, messId);
        Assert.Equal(2, members.Count);
        Assert.Equal(MemberRole.Manager, members[0].Role);
    }

    [Fact]
    public async Task ApproveAsync_ByNonManager_IsForbidden()
    {
        var (messId, joinCode) = await CreateMessWithRulesAsync();
        await SubmitProfileAsync(_applicantId, "Alice");
        var application = await _service.ApplyAsync(_applicantId, new ApplyToJoinRequest(joinCode, 1));

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => _service.ApproveAsync(_applicantId, messId, application.MemberId, new MembershipDecisionRequest(null)));
    }

    [Fact]
    public async Task RejectAsync_WithoutReason_Throws_AndLeavesApplicationPending()
    {
        var (messId, joinCode) = await CreateMessWithRulesAsync();
        await SubmitProfileAsync(_applicantId, "Alice");
        var application = await _service.ApplyAsync(_applicantId, new ApplyToJoinRequest(joinCode, 1));

        await Assert.ThrowsAsync<DomainException>(
            () => _service.RejectAsync(_managerId, messId, application.MemberId, new MembershipDecisionRequest(null)));

        var mine = await _service.GetMyMessesAsync(_applicantId);
        Assert.Equal(MembershipStatus.Pending, Assert.Single(mine).MyStatus);
    }

    [Fact]
    public async Task GetDetailsAsync_PendingApplicant_IsForbidden()
    {
        var (messId, joinCode) = await CreateMessWithRulesAsync();
        await SubmitProfileAsync(_applicantId, "Alice");
        await _service.ApplyAsync(_applicantId, new ApplyToJoinRequest(joinCode, 1));

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _service.GetDetailsAsync(_applicantId, messId));
    }

    [Fact]
    public async Task GetDetailsAsync_RegularMember_DoesNotSeeJoinCode()
    {
        var (messId, joinCode) = await CreateMessWithRulesAsync();
        await SubmitProfileAsync(_applicantId, "Alice");
        var application = await _service.ApplyAsync(_applicantId, new ApplyToJoinRequest(joinCode, 1));
        await _service.ApproveAsync(_managerId, messId, application.MemberId, new MembershipDecisionRequest(null));
        await _service.ActivateAsync(_managerId, messId, application.MemberId);

        var details = await _service.GetDetailsAsync(_applicantId, messId);

        Assert.Null(details.JoinCode);
        Assert.Equal(MemberRole.Member, details.MyRole);
    }
}
