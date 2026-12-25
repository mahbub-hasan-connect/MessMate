using MessMate.Application.Common.Exceptions;
using MessMate.Application.Features.Auth;
using MessMate.Application.Features.Messes;
using MessMate.Application.Features.Profiles;
using MessMate.Domain.Common;
using MessMate.Domain.Enums;
using MessMate.Tests.Application.Fakes;

namespace MessMate.Tests.Application;

/// <summary>
/// One-step sign-up: a new person creates or joins a mess while registering and lands in it,
/// and a failed sign-up never leaves an account behind.
/// </summary>
public sealed class SignUpServiceTests
{
    private readonly FakeMessRepository _messes = new();
    private readonly FakeMemberProfileRepository _profiles = new();
    private readonly FakeUserAccountService _accounts = new();
    private readonly MessService _messService;
    private readonly SignUpService _signUp;

    public SignUpServiceTests()
    {
        _messService = new MessService(_messes, _profiles, TimeProvider.System);
        _signUp = new SignUpService(_accounts, new FakeJwtTokenGenerator(), new ProfileService(_profiles), _messService,
            new JoinRequestService(_messes, _profiles, _accounts, TimeProvider.System));
    }

    private static SubmitProfileRequest Profile(string name) => new(
        name, "01711111111", "Dhaka", "Guardian", "01722222222", "Emergency", "01733333333", "Dhaka University");

    private Task<SignUpResponse> CreateAsync(string email, string messName = "Green View Mess") =>
        _signUp.SignUpAsync(new SignUpRequest(email, "Passw0rd!", Profile("Manager"), SignUpMode.CreateMess, messName, null, null));

    private Task<SignUpResponse> JoinAsync(string email, string? joinCode, int? rulesVersion, string name = "Alice") =>
        _signUp.SignUpAsync(new SignUpRequest(email, "Passw0rd!", Profile(name), SignUpMode.JoinMess, null, joinCode, rulesVersion));

    private async Task<string> JoinCodeAsync(SignUpResponse manager)
    {
        var managerUserId = Guid.Parse(manager.Token["token-for-".Length..]);
        return (await _messService.GetDetailsAsync(managerUserId, manager.MessId!.Value)).JoinCode!;
    }

    [Fact]
    public async Task CreatingAMess_MakesTheNewPersonItsManager_InOneStep()
    {
        var result = await CreateAsync("manager@example.com");

        var managerUserId = Guid.Parse(result.Token["token-for-".Length..]);
        var mess = await _messService.GetDetailsAsync(managerUserId, result.MessId!.Value);
        Assert.Equal(MemberRole.Manager, mess.MyRole);
        Assert.Equal(1, mess.CurrentRules?.Version);
    }

    [Fact]
    public async Task JoiningWithCodeAndAcceptedRules_LandsInTheMessAsAnActiveMember()
    {
        var manager = await CreateAsync("manager@example.com");
        var code = await JoinCodeAsync(manager);

        var alice = await JoinAsync("alice@example.com", code.ToLowerInvariant(), 1);

        Assert.Equal(manager.MessId, alice.MessId);
        var aliceUserId = Guid.Parse(alice.Token["token-for-".Length..]);
        var details = await _messService.GetDetailsAsync(aliceUserId, alice.MessId!.Value); // throws unless Active
        Assert.Equal(MemberRole.Member, details.MyRole);
        Assert.True(details.HasAcceptedCurrentRules);
    }

    [Fact]
    public async Task JoiningWithoutAcceptingTheRules_FailsAndCreatesNoAccount()
    {
        var manager = await CreateAsync("manager@example.com");
        var code = await JoinCodeAsync(manager);

        await Assert.ThrowsAsync<DomainException>(() => JoinAsync("alice@example.com", code, null));

        Assert.DoesNotContain("alice@example.com", _accounts.Emails);
    }

    [Fact]
    public async Task UnknownJoinCode_FailsAndCreatesNoAccount()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => JoinAsync("alice@example.com", "ZZZZZZZZ", 1));

        Assert.Empty(_accounts.Emails);
    }

    [Fact]
    public async Task InvalidProfileOrMessName_FailsAndCreatesNoAccount()
    {
        await Assert.ThrowsAsync<DomainException>(() => _signUp.SignUpAsync(new SignUpRequest(
            "x@example.com", "Passw0rd!", Profile("X") with { Phone = "abc" }, SignUpMode.CreateMess, "Mess", null, null)));
        await Assert.ThrowsAsync<DomainException>(() => CreateAsync("y@example.com", messName: "  "));

        Assert.Empty(_accounts.Emails);
    }

    [Fact]
    public async Task EmailAlreadyTaken_IsABusinessRuleError()
    {
        await CreateAsync("manager@example.com");

        var error = await Assert.ThrowsAsync<DomainException>(() => CreateAsync("manager@example.com", "Second Mess"));
        Assert.Contains("already taken", error.Message);
    }
}
