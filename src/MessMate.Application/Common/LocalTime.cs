namespace MessMate.Application.Common;

/// <summary>
/// Converts between UTC (how times are stored) and the mess's local time (how people think
/// about days and deadlines). Meal days and the cut-off are local, so this matters.
/// </summary>
/// <remarks>
/// Phase 1 assumption: every mess is in Bangladesh. Bangladesh Standard Time is a fixed
/// UTC+6 with no daylight saving, so a fixed offset is exact and works the same on Windows
/// and Linux. A per-mess time zone setting can replace this later without touching callers.
/// </remarks>
internal static class LocalTime
{
    /// <summary>Bangladesh Standard Time offset from UTC.</summary>
    public static readonly TimeSpan Offset = TimeSpan.FromHours(6);

    /// <summary>The current local date and time.</summary>
    public static DateTime Now(TimeProvider timeProvider) =>
        timeProvider.GetUtcNow().UtcDateTime + Offset;

    /// <summary>Today's local date.</summary>
    public static DateOnly Today(TimeProvider timeProvider) => DateOnly.FromDateTime(Now(timeProvider));

    /// <summary>The local date of a stored UTC time.</summary>
    public static DateOnly ToLocalDate(DateTime utc) => DateOnly.FromDateTime(utc + Offset);
}
