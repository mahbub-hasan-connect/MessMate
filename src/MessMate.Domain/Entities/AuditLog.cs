using MessMate.Domain.Common;

namespace MessMate.Domain.Entities;

/// <summary>
/// One line in the append-only change history: who changed what, when, from what, to what
/// (FR-SYS-01, FR-PERM-04). Rows are only ever added — never edited or deleted — so the
/// history can be trusted when members disagree about a number.
/// </summary>
public sealed class AuditLog : BaseEntity
{
    /// <summary>Maximum length of the old and new value texts.</summary>
    public const int ValueMaxLength = 1000;

    // Required by EF Core to rebuild the object from the database.
    private AuditLog()
    {
    }

    /// <summary>The mess the change happened in.</summary>
    public Guid MessId { get; private set; }

    /// <summary>The user who made the change.</summary>
    public Guid UserId { get; private set; }

    /// <summary>What kind of record changed, for example "MealEntry".</summary>
    public string EntityName { get; private set; } = string.Empty;

    /// <summary>The changed record's id.</summary>
    public Guid EntityId { get; private set; }

    /// <summary>What happened, for example "MealsChanged" or "PermissionGranted".</summary>
    public string Action { get; private set; } = string.Empty;

    /// <summary>The value before the change (readable text), if any.</summary>
    public string? OldValue { get; private set; }

    /// <summary>The value after the change (readable text), if any.</summary>
    public string? NewValue { get; private set; }

    /// <summary>When the change happened (UTC).</summary>
    public DateTime AtUtc { get; private set; }

    /// <summary>Records one change.</summary>
    public static AuditLog Record(
        Guid messId,
        Guid userId,
        string entityName,
        Guid entityId,
        string action,
        string? oldValue,
        string? newValue,
        DateTime nowUtc)
    {
        return new AuditLog
        {
            MessId = messId,
            UserId = userId,
            EntityName = Guard.Required(entityName, "Entity name", 100),
            EntityId = entityId,
            Action = Guard.Required(action, "Action", 100),
            OldValue = Truncate(oldValue),
            NewValue = Truncate(newValue),
            AtUtc = nowUtc
        };
    }

    // Why truncate instead of throw: a long value must never make the real change fail.
    private static string? Truncate(string? value) =>
        value is { Length: > ValueMaxLength } ? value[..ValueMaxLength] : value;
}
