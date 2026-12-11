using MessMate.Application.Common.Exceptions;
using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;

namespace MessMate.Application.Common;

/// <summary>
/// The "who may do this?" checks shared by every mess feature, so each rule is written once.
/// </summary>
internal static class MessAccess
{
    /// <summary>Loads a mess or throws <see cref="NotFoundException"/> (→ 404).</summary>
    public static async Task<Mess> GetRequiredAsync(
        this IMessRepository repository,
        Guid messId,
        CancellationToken cancellationToken) =>
        await repository.FindByIdAsync(messId, cancellationToken)
        ?? throw new NotFoundException("Mess not found.");

    /// <summary>Returns the caller's membership if it is Active, otherwise throws (→ 403).</summary>
    public static MessMember RequireActiveMember(Mess mess, Guid userId) =>
        mess.Members.SingleOrDefault(m => m.UserId == userId && m.IsActive)
        ?? throw new ForbiddenAccessException("You are not an active member of this mess.");

    /// <summary>Returns the caller's membership if they are the mess Manager, otherwise throws (→ 403).</summary>
    public static MessMember RequireManager(Mess mess, Guid userId)
    {
        var manager = mess.Manager;
        if (manager is null || manager.UserId != userId)
        {
            throw new ForbiddenAccessException("Only the mess Manager can do this.");
        }

        return manager;
    }
}
