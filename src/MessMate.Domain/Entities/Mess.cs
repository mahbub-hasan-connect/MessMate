using System.Security.Cryptography;
using MessMate.Domain.Common;
using MessMate.Domain.Enums;

namespace MessMate.Domain.Entities;

/// <summary>
/// A shared living group (hostel or flat) whose members share meals and costs.
/// This is the "aggregate root" for memberships and rules: all changes to them go
/// through methods on this class, so the business rules are checked in one place.
/// </summary>
/// <remarks>
/// Methods that look at <see cref="Members"/> or <see cref="Rules"/> need those
/// collections loaded from the database first (EF Core <c>Include</c>).
/// </remarks>
public sealed class Mess : BaseEntity
{
    /// <summary>Maximum length of the mess name.</summary>
    public const int NameMaxLength = 100;

    /// <summary>Number of characters in a join code.</summary>
    public const int JoinCodeLength = 8;

    // Letters and digits that are hard to confuse (no O/0, I/1) when typed from a chat message.
    private const string JoinCodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly List<MessMember> _members = [];
    private readonly List<MessRules> _rules = [];

    // Required by EF Core to rebuild the object from the database.
    private Mess()
    {
    }

    /// <summary>Display name, for example "Green View Mess".</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Short code an applicant enters to join this mess (FR-REG-04).</summary>
    public string JoinCode { get; private set; } = string.Empty;

    /// <summary>Latest time members can still turn off the next day's meals (FR-MEAL-04).</summary>
    public TimeOnly MealCutoffTime { get; private set; } = new(22, 0);

    /// <summary>Day of month when the rent notice is sent (FR-NOTIF-13). Default: the 6th.</summary>
    public int RentNoticeDay { get; private set; } = 6;

    /// <summary>Meal balance below which a low-balance warning is sent (FR-NOTIF-01).</summary>
    public decimal LowBalanceThreshold { get; private set; }

    /// <summary>
    /// Optional auto count: meals charged for a day nobody entered a count for.
    /// 0 (the default) means off, so only entered counts are charged.
    /// </summary>
    public int AutoMealsPerDay { get; private set; }

    /// <summary>
    /// Whether people without the link or code may ask to join. The Manager can switch it off.
    /// </summary>
    public bool AcceptsJoinRequests { get; private set; } = true;

    /// <summary>All memberships of this mess, including past and pending ones.</summary>
    public IReadOnlyCollection<MessMember> Members => _members.AsReadOnly();

    /// <summary>Every published rules version.</summary>
    public IReadOnlyCollection<MessRules> Rules => _rules.AsReadOnly();

    /// <summary>The rules version currently in force, or <c>null</c> if none was published yet.</summary>
    public MessRules? CurrentRules => _rules.MaxBy(r => r.Version);

    /// <summary>The single active Manager of the mess.</summary>
    public MessMember? Manager =>
        _members.SingleOrDefault(m => m.Role == MemberRole.Manager && m.IsActive);

    /// <summary>
    /// Creates a new mess. The creator automatically becomes its Manager.
    /// </summary>
    /// <param name="name">Display name of the mess.</param>
    /// <param name="creatorUserId">The user creating the mess.</param>
    /// <param name="nowUtc">The current time (UTC).</param>
    public static Mess Create(string name, Guid creatorUserId, DateTime nowUtc)
    {
        var mess = new Mess
        {
            Name = Guard.Required(name, "Mess name", NameMaxLength),
            JoinCode = GenerateJoinCode()
        };

        mess._members.Add(MessMember.CreateFounder(mess.Id, creatorUserId, nowUtc));
        return mess;
    }

    /// <summary>Renames the mess.</summary>
    public void Rename(string name)
    {
        Name = Guard.Required(name, "Mess name", NameMaxLength);
    }

    /// <summary>
    /// Creates a new join code, for example after the old one was shared too widely.
    /// The old code stops working immediately.
    /// </summary>
    public void RegenerateJoinCode()
    {
        JoinCode = GenerateJoinCode();
    }

    /// <summary>Updates the settings the Manager controls.</summary>
    /// <param name="mealCutoffTime">Latest time to turn off the next day's meals.</param>
    /// <param name="rentNoticeDay">Day of month (1–28) to send the rent notice.</param>
    /// <param name="lowBalanceThreshold">Balance that triggers a low-balance warning.</param>
    /// <param name="autoMealsPerDay">Meals charged on days with no entered count (0 = off).</param>
    public void UpdateSettings(TimeOnly mealCutoffTime, int rentNoticeDay, decimal lowBalanceThreshold, int autoMealsPerDay)
    {
        // Why 28: every month has at least 28 days, so the notice is never skipped in February.
        if (rentNoticeDay is < 1 or > 28)
        {
            throw new DomainException("Rent notice day must be between 1 and 28.");
        }

        var validThreshold = Guard.NotNegative(lowBalanceThreshold, "Low-balance threshold");
        var validAutoMeals = (int)MealEntry.EnsureValidCount(autoMealsPerDay);

        MealCutoffTime = mealCutoffTime;
        RentNoticeDay = rentNoticeDay;
        LowBalanceThreshold = validThreshold;
        AutoMealsPerDay = validAutoMeals;
    }

    /// <summary>
    /// The moment after which a member can no longer change their own meals for
    /// <paramref name="date"/>: the evening before, at <see cref="MealCutoffTime"/> (FR-MEAL-04).
    /// </summary>
    /// <example>Cut-off 22:00 → meals for 24 Nov can be changed until 23 Nov, 22:00.</example>
    public DateTime MealChangeDeadline(DateOnly date) => date.AddDays(-1).ToDateTime(MealCutoffTime);

    /// <summary>
    /// True if a member may still turn their own meals on or off for <paramref name="date"/>
    /// without the Manager's help (FR-MEAL-03). <paramref name="nowLocal"/> must be the
    /// mess's local time, because the cut-off is a local clock time.
    /// </summary>
    public bool CanSelfServeMeals(DateOnly date, DateTime nowLocal) => nowLocal < MealChangeDeadline(date);

    /// <summary>
    /// Publishes a new version of the rules. Existing members must accept it again (FR-REG-10).
    /// </summary>
    /// <returns>The newly created rules version.</returns>
    public MessRules PublishRules(string content, DateTime nowUtc)
    {
        var nextVersion = (CurrentRules?.Version ?? 0) + 1;
        var rules = MessRules.Create(Id, nextVersion, content, nowUtc);

        _rules.Add(rules);
        return rules;
    }

    /// <summary>
    /// Submits an application to join this mess (FR-REG-04, FR-REG-05).
    /// </summary>
    /// <param name="userId">The applicant's user id.</param>
    /// <param name="acceptedRulesVersion">
    /// The rules version the applicant ticked as accepted. Must match the current version,
    /// so nobody joins under rules they never saw. Ignored when no rules are published yet.
    /// </param>
    /// <param name="nowUtc">The current time (UTC).</param>
    /// <returns>The membership in <see cref="MembershipStatus.Pending"/> status.</returns>
    public MessMember ApplyToJoin(Guid userId, int? acceptedRulesVersion, DateTime nowUtc)
    {
        var currentRules = CurrentRules;
        if (currentRules is not null && acceptedRulesVersion != currentRules.Version)
        {
            throw new DomainException("You must accept the current mess rules before applying.");
        }

        // Why reuse: a person who left or was rejected keeps one membership record,
        // so their history stays together (and the database allows one row per user per mess).
        var member = _members.SingleOrDefault(m => m.UserId == userId);
        if (member is null)
        {
            member = MessMember.CreateApplicant(Id, userId, nowUtc);
            _members.Add(member);
        }
        else
        {
            member.Reapply(nowUtc);
        }

        if (currentRules is not null)
        {
            member.AcceptRules(currentRules, nowUtc);
        }

        return member;
    }

    /// <summary>
    /// Joins the mess with its join code: the person becomes an Active member immediately,
    /// after accepting the current rules (the join code is the Manager's invitation).
    /// </summary>
    /// <param name="userId">The person joining.</param>
    /// <param name="acceptedRulesVersion">The rules version they ticked as accepted.</param>
    /// <param name="nowUtc">The current time (UTC); becomes their join date.</param>
    public MessMember JoinWithCode(Guid userId, int? acceptedRulesVersion, DateTime nowUtc)
    {
        var member = ApplyToJoin(userId, acceptedRulesVersion, nowUtc);
        member.ActivateOnJoin(nowUtc);
        return member;
    }

    /// <summary>Allows or stops new join requests; requests already waiting stay.</summary>
    public void AllowJoinRequests(bool allow) => AcceptsJoinRequests = allow;

    /// <summary>
    /// Someone without the link or code asks to be let in. Nothing in the mess changes until
    /// the Manager approves (<see cref="Admit"/>).
    /// </summary>
    /// <param name="userId">The person asking.</param>
    /// <param name="note">Optional message to the Manager.</param>
    /// <param name="acceptedRulesVersion">The rules version they ticked as accepted.</param>
    /// <param name="nowUtc">The current time (UTC).</param>
    public JoinRequest RequestToJoin(Guid userId, string? note, int? acceptedRulesVersion, DateTime nowUtc)
    {
        if (!AcceptsJoinRequests)
        {
            throw new DomainException("This mess takes no requests now. Ask the manager for the invite link.");
        }

        if (_members.Any(m => m.UserId == userId && m.IsActive))
        {
            throw new DomainException("You are already in this mess.");
        }

        if (CurrentRules is { } rules && acceptedRulesVersion != rules.Version)
        {
            throw new DomainException("You must accept the current mess rules before asking to join.");
        }

        return JoinRequest.Create(Id, userId, note, acceptedRulesVersion, nowUtc);
    }

    /// <summary>
    /// The Manager approves a join request: the person becomes an Active member from now. If the rules
    /// changed since they asked, they are recorded with the version they accepted and the app asks
    /// them to accept the new one.
    /// </summary>
    public MessMember Admit(JoinRequest request, Guid managerUserId, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.MessId != Id)
        {
            throw new DomainException("This request belongs to another mess.");
        }

        request.Approve(nowUtc);

        var member = _members.SingleOrDefault(m => m.UserId == request.UserId);
        if (member is null)
        {
            member = MessMember.CreateApplicant(Id, request.UserId, nowUtc);
            _members.Add(member);
        }
        else
        {
            member.Reapply(nowUtc);
        }

        if (_rules.SingleOrDefault(r => r.Version == request.AcceptedRulesVersion) is { } accepted)
        {
            member.AcceptRules(accepted, nowUtc);
        }

        member.Approve(managerUserId);
        member.Activate(nowUtc);
        return member;
    }

    /// <summary>
    /// Records that an existing member accepted the current rules version after it changed.
    /// </summary>
    public void AcceptCurrentRules(Guid memberId, DateTime nowUtc)
    {
        var rules = CurrentRules ?? throw new DomainException("This mess has no published rules.");
        GetMember(memberId).AcceptRules(rules, nowUtc);
    }

    /// <summary>
    /// Hands the Manager role to another active member. The current Manager becomes a
    /// regular member, so there is always exactly one Manager (FR-PERM-01, FR-REG-11).
    /// </summary>
    /// <param name="newManagerMemberId">Membership id of the member who becomes Manager.</param>
    public void TransferManagerRole(Guid newManagerMemberId)
    {
        var newManager = GetMember(newManagerMemberId);
        if (!newManager.IsActive)
        {
            throw new DomainException("Only an active member can become Manager.");
        }

        var currentManager = Manager;
        if (currentManager?.Id == newManager.Id)
        {
            return; // Already the Manager; nothing to change.
        }

        currentManager?.DemoteToMember();
        newManager.PromoteToManager();
    }

    /// <summary>
    /// Makes an active member a co-host (bazar and meals only) or takes it back. The Manager can
    /// name any number of co-hosts.
    /// </summary>
    public void SetCoHost(Guid memberId, bool isCoHost)
    {
        var member = GetMember(memberId);
        if (member.Role == MemberRole.Manager)
        {
            throw new DomainException("The Manager already has every right and cannot be a co-host.");
        }

        if (isCoHost && !member.IsActive)
        {
            throw new DomainException("Only an active member can be a co-host.");
        }

        member.SetCoHost(isCoHost);
    }

    /// <summary>Finds a membership of this mess by id.</summary>
    /// <exception cref="DomainException">When the member does not belong to this mess.</exception>
    public MessMember GetMember(Guid memberId)
    {
        return _members.SingleOrDefault(m => m.Id == memberId)
            ?? throw new DomainException("Member not found in this mess.");
    }

    /// <summary>Generates a random join code using a cryptographically secure generator.</summary>
    private static string GenerateJoinCode()
    {
        return RandomNumberGenerator.GetString(JoinCodeAlphabet, JoinCodeLength);
    }
}
