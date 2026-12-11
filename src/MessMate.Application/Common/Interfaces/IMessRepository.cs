using MessMate.Domain.Entities;

namespace MessMate.Application.Common.Interfaces;

/// <summary>
/// Persistence for the <see cref="Mess"/> aggregate. Every method that returns a mess
/// returns it fully loaded (members, their rule acceptances, and all rules versions),
/// because the aggregate's business rules need those collections to work correctly.
/// </summary>
public interface IMessRepository
{
    /// <summary>Finds a mess by id, or null if it does not exist.</summary>
    Task<Mess?> FindByIdAsync(Guid messId, CancellationToken cancellationToken = default);

    /// <summary>Finds a mess by its join code (case-insensitive), or null if no mess uses it.</summary>
    Task<Mess?> FindByJoinCodeAsync(string joinCode, CancellationToken cancellationToken = default);

    /// <summary>Every mess the user has any membership in (active, pending, left, ...).</summary>
    Task<IReadOnlyList<Mess>> FindByMemberUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Marks a newly created mess (and its founder membership) to be inserted on the next save.</summary>
    void Add(Mess mess);

    /// <summary>Persists all pending changes.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
