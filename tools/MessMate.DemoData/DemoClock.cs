namespace MessMate.DemoData;

/// <summary>
/// A clock the seeder moves, so the app's own rules can be used to write last month's records
/// (join dates, meal cut-off, closing a month). It never goes past the real time.
/// </summary>
internal sealed class DemoClock : TimeProvider
{
    private static readonly TimeSpan BangladeshOffset = TimeSpan.FromHours(6);

    private readonly DateTimeOffset _realNow;
    private DateTimeOffset _utcNow;

    public DemoClock(DateTimeOffset realNow)
    {
        _realNow = realNow.ToUniversalTime();
        _utcNow = _realNow;
        Today = DateOnly.FromDateTime(_realNow.ToOffset(BangladeshOffset).DateTime);
    }

    /// <summary>The real date in Bangladesh.</summary>
    public DateOnly Today { get; }

    public override DateTimeOffset GetUtcNow() => _utcNow;

    /// <summary>Moves to a Bangladesh date and hour, or to the real time when that is still ahead.</summary>
    public void Set(DateOnly date, int hour)
    {
        var wanted = new DateTimeOffset(date.ToDateTime(new TimeOnly(hour, 0)), BangladeshOffset).ToUniversalTime();
        _utcNow = wanted < _realNow ? wanted : _realNow;
    }

    /// <summary>Moves back to the real time.</summary>
    public void SetToNow() => _utcNow = _realNow;
}
