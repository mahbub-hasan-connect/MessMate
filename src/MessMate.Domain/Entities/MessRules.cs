using MessMate.Domain.Common;

namespace MessMate.Domain.Entities;

/// <summary>
/// One published version of a mess's rules (meal-off deadline, guests, cleanliness, …).
/// </summary>
/// <remarks>
/// Rules are never edited in place. Publishing a change creates a new version, so we
/// can always prove which exact text a member accepted (FR-REG-06, FR-REG-10).
/// </remarks>
public sealed class MessRules : BaseEntity
{
    /// <summary>Maximum length of the rules text.</summary>
    public const int ContentMaxLength = 10_000;

    // Required by EF Core to rebuild the object from the database.
    private MessRules()
    {
    }

    /// <summary>The mess these rules belong to.</summary>
    public Guid MessId { get; private set; }

    /// <summary>Version number, starting at 1 and increasing by 1 on each publish.</summary>
    public int Version { get; private set; }

    /// <summary>The full rules text shown to applicants and members.</summary>
    public string Content { get; private set; } = string.Empty;

    /// <summary>When this version took effect (UTC).</summary>
    public DateTime EffectiveFromUtc { get; private set; }

    /// <summary>
    /// Creates a new rules version. Only <see cref="Mess.PublishRules"/> may call this,
    /// so version numbers always stay in sequence.
    /// </summary>
    internal static MessRules Create(Guid messId, int version, string content, DateTime nowUtc)
    {
        return new MessRules
        {
            MessId = messId,
            Version = version,
            Content = Guard.Required(content, "Rules text", ContentMaxLength),
            EffectiveFromUtc = nowUtc
        };
    }
}
