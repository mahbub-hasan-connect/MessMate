namespace MessMate.Domain.Common;

/// <summary>
/// Base type for every entity in the system.
/// Gives each record a unique identifier and audit timestamps.
/// </summary>
/// <remarks>
/// The timestamps are filled in automatically by the database context when
/// changes are saved, so business code never has to remember to set them.
/// </remarks>
public abstract class BaseEntity
{
    /// <summary>Unique identifier of the entity.</summary>
    public Guid Id { get; protected set; } = Guid.NewGuid();

    /// <summary>When the entity was first saved (UTC).</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>When the entity was last modified (UTC); <c>null</c> if never modified.</summary>
    public DateTime? UpdatedAtUtc { get; private set; }
}
