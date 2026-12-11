using System.ComponentModel.DataAnnotations;

namespace MessMate.Application.Features.Messes;

// Request bodies for the mess endpoints. Kept together because each is a one-liner;
// the Domain entities still validate every value, these attributes only give a
// quick 400 for obviously missing fields.

/// <summary>Create a new mess; the caller becomes its Manager.</summary>
/// <param name="Name">Display name, for example "Green View Mess".</param>
public sealed record CreateMessRequest([Required] string Name);

/// <summary>Publish a new version of the mess rules (Manager only).</summary>
/// <param name="Content">The full rules text.</param>
public sealed record PublishRulesRequest([Required] string Content);

/// <summary>Apply to join a mess using its join code (FR-REG-04, FR-REG-05).</summary>
/// <param name="JoinCode">The 8-character code shared by the Manager.</param>
/// <param name="AcceptedRulesVersion">
/// The rules version the applicant read and accepted (from the join preview).
/// Leave empty only if the mess has not published any rules yet.
/// </param>
public sealed record ApplyToJoinRequest(
    [Required] string JoinCode,
    int? AcceptedRulesVersion);

/// <summary>The Manager's decision on an application.</summary>
/// <param name="Note">Optional when approving; required when rejecting (the reason).</param>
public sealed record MembershipDecisionRequest(string? Note);

/// <summary>The Manager-controlled mess settings (all are sent together).</summary>
/// <param name="MealCutoffTime">Latest local time to change the next day's meals, e.g. "22:00:00".</param>
/// <param name="RentNoticeDay">Day of the month (1–28) when the rent notice is sent.</param>
/// <param name="LowBalanceThreshold">Meal balance (৳) below which a warning is sent.</param>
/// <param name="AutoMealsPerDay">
/// Optional auto count: meals charged on days nobody entered a count for (0 = off, up to 10).
/// </param>
public sealed record UpdateMessSettingsRequest(
    TimeOnly MealCutoffTime,
    int RentNoticeDay,
    decimal LowBalanceThreshold,
    [Range(0, 10)] int AutoMealsPerDay);

/// <summary>Body of "set a member's monthly rent".</summary>
/// <param name="MonthlyRent">Room rent per month in BDT (0 or more).</param>
public sealed record SetRentRequest(decimal MonthlyRent);
