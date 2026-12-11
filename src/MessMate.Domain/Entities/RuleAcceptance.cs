using MessMate.Domain.Common;

namespace MessMate.Domain.Entities;

/// <summary>
/// Proof that a member read and accepted a specific version of the mess rules (FR-REG-06).
/// </summary>
public sealed class RuleAcceptance : BaseEntity
{
    // Required by EF Core to rebuild the object from the database.
    private RuleAcceptance()
    {
    }

    /// <summary>The membership that accepted the rules.</summary>
    public Guid MessMemberId { get; private set; }

    /// <summary>The exact rules version that was accepted.</summary>
    public Guid MessRulesId { get; private set; }

    /// <summary>
    /// Copy of the version number, stored so lists can show "accepted v3"
    /// without loading the full rules text.
    /// </summary>
    public int RulesVersion { get; private set; }

    /// <summary>When the member ticked "I have read and agree" (UTC).</summary>
    public DateTime AcceptedAtUtc { get; private set; }

    /// <summary>Records an acceptance. Created only through <see cref="MessMember.AcceptRules"/>.</summary>
    internal static RuleAcceptance Create(Guid messMemberId, MessRules rules, DateTime nowUtc)
    {
        return new RuleAcceptance
        {
            MessMemberId = messMemberId,
            MessRulesId = rules.Id,
            RulesVersion = rules.Version,
            AcceptedAtUtc = nowUtc
        };
    }
}
