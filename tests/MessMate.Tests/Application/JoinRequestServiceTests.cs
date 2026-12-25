using MessMate.Application.Common.Exceptions;
using MessMate.Application.Features.Auth;
using MessMate.Application.Features.Messes;
using MessMate.Application.Features.Profiles;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;
using MessMate.Tests.Application.Fakes;

namespace MessMate.Tests.Application;

/// <summary>Joining by asking the Manager: finding the mess, waiting, approval, decline and cancelling.</summary>
public sealed class JoinRequestServiceTests
{
    private const string ManagerPhone = "01711111111";
    private const string ManagerEmail = "manager@example.com";
    private readonly FakeMessRepository _messes = new();
    private readonly FakeMemberProfileRepository _profiles = new();
    private readonly FakeUserAccountService _accounts = new();
    private readonly MessService _messService;
    private readonly JoinRequestService _service;
    private readonly SignUpService _signUp;

    public JoinRequestServiceTests()
    {
        _messService = new MessService(_messes, _profiles, TimeProvider.System);
        _service = new JoinRequestService(_messes, _profiles, _accounts, TimeProvider.System);
        _signUp = new SignUpService(_accounts, new FakeJwtTokenGenerator(), new ProfileService(_profiles), _messService, _service);
    }

    private static SubmitProfileRequest Profile(string name, string phone) =>
        new(name, phone, "Dhaka", "Guardian", "01722222222", "Emergency", "01733333333", "BUET");

    private static Guid UserOf(SignUpResponse response) => Guid.Parse(response.Token["token-for-".Length..]);

    private async Task<(Guid UserId, Guid MessId)> CreateMessAsync(string email = ManagerEmail, string phone = ManagerPhone, string name = "Green View Mess")
    {
        var result = await _signUp.SignUpAsync(new SignUpRequest(email, "Passw0rd!", Profile("Imran", phone), SignUpMode.CreateMess, name, null, null));
        return (UserOf(result), result.MessId!.Value);
    }

    private Task<SignUpResponse> SignUpAskingAsync(Guid messId, int? rulesVersion = 1, string? note = "Nayeem's friend") =>
        _signUp.SignUpAsync(new SignUpRequest(
            "alice@example.com", "Passw0rd!", Profile("Alice", "01744444444"), SignUpMode.RequestMess, null, null, rulesVersion, messId, note));

    [Theory]
    [InlineData(ManagerPhone)]
    [InlineData(" 017-1111 1111 ")]
    [InlineData(ManagerEmail)]
    [InlineData("Manager@Example.com")]
    public async Task FindByManager_ByExactPhoneOrEmail_ShowsTheMessAndItsManager(string contact)
    {
        var (_, messId) = await CreateMessAsync();

        var found = Assert.Single(await _service.FindByManagerAsync(contact));

        Assert.Equal((messId, "Green View Mess", "Imran"), (found.MessId, found.Name, found.ManagerName));
        Assert.Equal(1, found.CurrentRules?.Version);
    }

    [Fact]
    public async Task FindByManager_PartOfANumber_OrAPlainMember_FindsNothing()
    {
        var (managerId, messId) = await CreateMessAsync();
        var alice = UserOf(await SignUpAskingAsync(messId));
        await ApproveAsync(managerId, messId);
        Assert.Equal(MemberRole.Member, (await _messService.GetDetailsAsync(alice, messId)).MyRole);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.FindByManagerAsync("0171111"));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.FindByManagerAsync("01744444444"));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.FindByManagerAsync("alice@example.com"));
    }

    private async Task ApproveAsync(Guid managerId, Guid messId) =>
        await _service.DecideAsync(managerId, messId, Assert.Single(await _service.ListPendingAsync(managerId, messId)).RequestId, approve: true);

    [Fact]
    public async Task SigningUpWithARequest_WaitsOutsideTheMess()
    {
        var (managerId, messId) = await CreateMessAsync();

        var result = await SignUpAskingAsync(messId);

        Assert.Null(result.MessId);
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _messService.GetDetailsAsync(UserOf(result), messId));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _messService.GetMembersAsync(UserOf(result), messId));
        Assert.Empty(await _messService.GetMyMessesAsync(UserOf(result)));
        Assert.Single(await _messService.GetMembersAsync(managerId, messId));

        var mine = await _service.GetMineAsync(UserOf(result));
        Assert.Equal(("Green View Mess", "Imran", JoinRequestStatus.Pending), (mine!.MessName, mine.ManagerName, mine.Status));
    }

    [Fact]
    public async Task TheManager_SeesWhoAsks_AndApprovingLetsThemIn()
    {
        var (managerId, messId) = await CreateMessAsync();
        var alice = UserOf(await SignUpAskingAsync(messId));

        var request = Assert.Single(await _service.ListPendingAsync(managerId, messId));
        Assert.Equal(("Alice", "alice@example.com", "Nayeem's friend"), (request.Profile.FullName, request.Email, request.Note));
        await _service.DecideAsync(managerId, messId, request.RequestId, approve: true);

        var details = await _messService.GetDetailsAsync(alice, messId);
        Assert.Equal(MemberRole.Member, details.MyRole);
        Assert.True(details.HasAcceptedCurrentRules);
        Assert.Null(await _service.GetMineAsync(alice));
        Assert.Empty(await _service.ListPendingAsync(managerId, messId));
        await Assert.ThrowsAsync<DomainException>(() => _service.DecideAsync(managerId, messId, request.RequestId, approve: false));
    }

    [Fact]
    public async Task RulesChangedWhileWaiting_TheNewMemberMustAcceptThemInTheApp()
    {
        var (managerId, messId) = await CreateMessAsync();
        var alice = UserOf(await SignUpAskingAsync(messId));
        await _messService.PublishRulesAsync(managerId, messId, new PublishRulesRequest("New rules"));

        await ApproveAsync(managerId, messId);

        Assert.False((await _messService.GetDetailsAsync(alice, messId)).HasAcceptedCurrentRules);
    }

    [Fact]
    public async Task Declined_ThePersonIsTold_AndMayAskAgain()
    {
        var (managerId, messId) = await CreateMessAsync();
        var alice = UserOf(await SignUpAskingAsync(messId));
        await _service.DecideAsync(managerId, messId, _messes.JoinRequests.Single().Id, approve: false);

        Assert.Equal(JoinRequestStatus.Rejected, (await _service.GetMineAsync(alice))!.Status);
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _messService.GetDetailsAsync(alice, messId));

        await _service.RequestAsync(alice, new RequestToJoinRequest(messId, null, 1));
        Assert.Equal(JoinRequestStatus.Pending, (await _service.GetMineAsync(alice))!.Status);
    }

    [Fact]
    public async Task OneOpenRequestAtATime_UntilItIsCancelled()
    {
        var (managerId, messId) = await CreateMessAsync();
        var (_, otherMess) = await CreateMessAsync("other@example.com", "01755555555", "Other Mess");
        var alice = UserOf(await SignUpAskingAsync(messId));

        await Assert.ThrowsAsync<DomainException>(() => _service.RequestAsync(alice, new RequestToJoinRequest(otherMess, null, 1)));

        await _service.CancelMineAsync(alice);
        Assert.Null(await _service.GetMineAsync(alice));
        Assert.Empty(await _service.ListPendingAsync(managerId, messId));
        await _service.RequestAsync(alice, new RequestToJoinRequest(otherMess, null, 1));
    }

    [Fact]
    public async Task GettingTheCodeWhileWaiting_JoinsAtOnce_AndDropsTheRequest()
    {
        var (managerId, messId) = await CreateMessAsync();
        var alice = UserOf(await SignUpAskingAsync(messId));
        var code = (await _messService.GetDetailsAsync(managerId, messId)).JoinCode!;

        await _messService.JoinAsync(alice, new JoinMessRequest(code, 1));

        Assert.Equal(2, (await _messService.GetMembersAsync(managerId, messId)).Count);
        Assert.Empty(await _service.ListPendingAsync(managerId, messId));
        Assert.Null(await _service.GetMineAsync(alice));
    }

    [Fact]
    public async Task ARequestFromAFormerMember_LeavesTheirOldMembershipAsItWas()
    {
        var (managerId, messId) = await CreateMessAsync();
        var alice = UserOf(await SignUpAskingAsync(messId));
        await ApproveAsync(managerId, messId);
        var membership = (await _messes.FindByIdAsync(messId))!.Members.Single(m => m.UserId == alice);
        await _messService.RemoveMemberAsync(managerId, messId, membership.Id);

        await _service.RequestAsync(alice, new RequestToJoinRequest(messId, null, 1));

        Assert.Equal(MembershipStatus.Left, membership.Status);
        Assert.NotNull(membership.JoinedAtUtc);
        await ApproveAsync(managerId, messId);
        Assert.True(membership.IsActive);
    }

    [Fact]
    public async Task RequestsSwitchedOff_NobodyCanAsk_AndNoAccountIsMade()
    {
        var (managerId, messId) = await CreateMessAsync();
        Assert.False((await _service.AllowAsync(managerId, messId, allow: false)).AcceptsJoinRequests);

        await Assert.ThrowsAsync<DomainException>(() => _service.FindByManagerAsync(ManagerPhone));
        await Assert.ThrowsAsync<DomainException>(() => SignUpAskingAsync(messId));
        Assert.DoesNotContain("alice@example.com", _accounts.Emails);
    }

    [Fact]
    public async Task AskingWithoutTheRules_WithALongNote_OrForNoMess_CreatesNoAccount()
    {
        var (_, messId) = await CreateMessAsync();

        await Assert.ThrowsAsync<DomainException>(() => SignUpAskingAsync(messId, rulesVersion: null));
        await Assert.ThrowsAsync<DomainException>(() => SignUpAskingAsync(messId, note: new string('x', JoinRequest.NoteMaxLength + 1)));
        await Assert.ThrowsAsync<NotFoundException>(() => SignUpAskingAsync(Guid.NewGuid()));
        Assert.DoesNotContain("alice@example.com", _accounts.Emails);
    }

    [Fact]
    public async Task AskingForTheMessYouLiveIn_IsRefused()
    {
        var (managerId, messId) = await CreateMessAsync();

        await Assert.ThrowsAsync<DomainException>(() => _service.RequestAsync(managerId, new RequestToJoinRequest(messId, null, 1)));
    }

    [Fact]
    public async Task OnlyTheManagerOfThatMess_MaySeeDecideOrSwitch()
    {
        var (managerId, messId) = await CreateMessAsync();
        var (otherManager, otherMess) = await CreateMessAsync("other@example.com", "01755555555", "Other Mess");
        var alice = UserOf(await SignUpAskingAsync(messId));
        var requestId = _messes.JoinRequests.Single().Id;

        foreach (var outsider in new[] { otherManager, alice })
        {
            await Assert.ThrowsAsync<ForbiddenAccessException>(() => _service.ListPendingAsync(outsider, messId));
            await Assert.ThrowsAsync<ForbiddenAccessException>(() => _service.DecideAsync(outsider, messId, requestId, approve: true));
            await Assert.ThrowsAsync<ForbiddenAccessException>(() => _service.AllowAsync(outsider, messId, allow: false));
        }

        // Nor through their own mess.
        await Assert.ThrowsAsync<NotFoundException>(() => _service.DecideAsync(otherManager, otherMess, requestId, approve: true));
        Assert.Single(await _service.ListPendingAsync(managerId, messId));
    }
}
