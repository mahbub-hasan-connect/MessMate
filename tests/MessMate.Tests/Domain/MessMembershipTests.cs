using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Tests.Domain;

/// <summary>
/// Business-rule tests for creating a mess and managing memberships.
/// Naming pattern: Method_Scenario_ExpectedResult.
/// </summary>
public sealed class MessMembershipTests
{
    private static readonly DateTime Now = new(2026, 11, 22, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid FounderId = Guid.NewGuid();

    [Fact]
    public void Create_NewMess_CreatorIsTheOnlyActiveManager()
    {
        var mess = Mess.Create("Green View Mess", FounderId, Now);

        var manager = Assert.Single(mess.Members);
        Assert.Equal(FounderId, manager.UserId);
        Assert.Equal(MemberRole.Manager, manager.Role);
        Assert.Equal(MembershipStatus.Active, manager.Status);
        Assert.Equal(Mess.JoinCodeLength, mess.JoinCode.Length);
    }

    [Fact]
    public void ApplyToJoin_WithoutAcceptingCurrentRules_Throws()
    {
        var mess = Mess.Create("Green View Mess", FounderId, Now);
        mess.PublishRules("Meal off before 10 pm.", Now);

        Assert.Throws<DomainException>(() => mess.ApplyToJoin(Guid.NewGuid(), acceptedRulesVersion: null, Now));
    }

    [Fact]
    public void ApplyToJoin_AcceptingCurrentRules_CreatesPendingMemberWithAcceptance()
    {
        var mess = Mess.Create("Green View Mess", FounderId, Now);
        var rules = mess.PublishRules("Meal off before 10 pm.", Now);

        var applicant = mess.ApplyToJoin(Guid.NewGuid(), rules.Version, Now);

        Assert.Equal(MembershipStatus.Pending, applicant.Status);
        Assert.True(applicant.HasAccepted(rules));
    }

    [Fact]
    public void ApplyToJoin_WhileAlreadyActive_Throws()
    {
        var mess = Mess.Create("Green View Mess", FounderId, Now);

        Assert.Throws<DomainException>(() => mess.ApplyToJoin(FounderId, acceptedRulesVersion: null, Now));
    }

    [Fact]
    public void Approve_ThenActivate_MovesPendingToActive()
    {
        var mess = Mess.Create("Green View Mess", FounderId, Now);
        var applicant = mess.ApplyToJoin(Guid.NewGuid(), acceptedRulesVersion: null, Now);

        applicant.Approve(FounderId);
        applicant.Activate(Now);

        Assert.True(applicant.IsActive);
        Assert.Equal(FounderId, applicant.ReviewedByUserId);
    }

    [Fact]
    public void Reject_WithoutReason_Throws()
    {
        var mess = Mess.Create("Green View Mess", FounderId, Now);
        var applicant = mess.ApplyToJoin(Guid.NewGuid(), acceptedRulesVersion: null, Now);

        Assert.Throws<DomainException>(() => applicant.Reject(FounderId, reason: " "));

        // A failed rejection must not change the application.
        Assert.Equal(MembershipStatus.Pending, applicant.Status);
    }

    [Fact]
    public void MarkAsLeft_WhenManager_Throws()
    {
        var mess = Mess.Create("Green View Mess", FounderId, Now);

        Assert.Throws<DomainException>(() => mess.Manager!.MarkAsLeft(Now));
    }

    [Fact]
    public void TransferManagerRole_ToActiveMember_KeepsExactlyOneManager()
    {
        var mess = Mess.Create("Green View Mess", FounderId, Now);
        var member = mess.ApplyToJoin(Guid.NewGuid(), acceptedRulesVersion: null, Now);
        member.Approve(FounderId);
        member.Activate(Now);

        mess.TransferManagerRole(member.Id);

        Assert.Single(mess.Members, m => m.Role == MemberRole.Manager);
        Assert.Same(member, mess.Manager);
    }

    [Fact]
    public void PublishRules_Twice_IncrementsVersion()
    {
        var mess = Mess.Create("Green View Mess", FounderId, Now);

        mess.PublishRules("Version one", Now);
        var second = mess.PublishRules("Version two", Now);

        Assert.Equal(2, second.Version);
        Assert.Same(second, mess.CurrentRules);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(29)]
    public void UpdateSettings_RentNoticeDayOutOfRange_Throws(int day)
    {
        var mess = Mess.Create("Green View Mess", FounderId, Now);

        Assert.Throws<DomainException>(() => mess.UpdateSettings(new TimeOnly(22, 0), day, 0, 0));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(11)]
    public void UpdateSettings_AutoMealsOutOfRange_Throws(int autoMeals)
    {
        var mess = Mess.Create("Green View Mess", FounderId, Now);

        Assert.Throws<DomainException>(() => mess.UpdateSettings(new TimeOnly(22, 0), 6, 0, autoMeals));
        Assert.Equal(0, mess.AutoMealsPerDay); // unchanged, still off
    }
}
