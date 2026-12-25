using MessMate.Domain.Entities;

namespace MessMate.Application.Common.Interfaces;

/// <summary>
/// Persistence for <see cref="MemberProfile"/>, written against the Domain entity
/// only. Application code never references EF Core or PostgreSQL directly — that
/// keeps the Application layer's use cases testable with a hand-written fake,
/// with no database and no extra test packages required.
/// </summary>
public interface IMemberProfileRepository
{
    /// <summary>Finds the profile belonging to the given user, if one has been submitted.</summary>
    /// <param name="userId">The user's unique id.</param>
    /// <param name="cancellationToken">Allows the caller to cancel the operation.</param>
    Task<MemberProfile?> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds the profiles of several users in one database call (for member lists),
    /// instead of one call per member. Users without a profile are simply absent.
    /// </summary>
    /// <param name="userIds">The users to look up.</param>
    /// <param name="cancellationToken">Allows the caller to cancel the operation.</param>
    Task<IReadOnlyList<MemberProfile>> FindByUserIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);

    /// <summary>Users whose own phone number is exactly this one (plain digits).</summary>
    Task<IReadOnlyList<Guid>> FindUserIdsByPhoneAsync(string phone, CancellationToken cancellationToken = default);

    /// <summary>Marks a newly created profile to be inserted on the next save.</summary>
    /// <param name="profile">The profile to add.</param>
    void Add(MemberProfile profile);

    /// <summary>The member's pending profile change request in a mess, if any.</summary>
    Task<ProfileChangeRequest?> FindPendingChangeAsync(Guid messMemberId, CancellationToken cancellationToken = default);

    /// <summary>A profile change request by id, if it belongs to the mess.</summary>
    Task<ProfileChangeRequest?> FindChangeAsync(Guid messId, Guid requestId, CancellationToken cancellationToken = default);

    /// <summary>Every pending profile change request in a mess, oldest first.</summary>
    Task<IReadOnlyList<ProfileChangeRequest>> ListPendingChangesAsync(Guid messId, CancellationToken cancellationToken = default);

    /// <summary>Marks a new profile change request to be inserted on the next save.</summary>
    void AddChange(ProfileChangeRequest request);

    /// <summary>Persists all pending changes.</summary>
    /// <param name="cancellationToken">Allows the caller to cancel the operation.</param>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
