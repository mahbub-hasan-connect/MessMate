namespace MessMate.Domain.Enums;

/// <summary>Whether a month's records can still be changed.</summary>
public enum MonthStatus
{
    /// <summary>The month is running; meals, bazar and deposits can be recorded.</summary>
    Open = 0,

    /// <summary>The Manager closed the month; its numbers are final (FR-CALC).</summary>
    Closed = 1
}
