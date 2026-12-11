namespace MessMate.Domain.Common;

/// <summary>
/// Thrown when an operation would break a business rule
/// (for example, approving a member who is not waiting for approval).
/// </summary>
/// <remarks>
/// The API layer translates this exception into a 400 Bad Request response,
/// so the client receives a clear message instead of a server error.
/// </remarks>
public sealed class DomainException : Exception
{
    /// <summary>Creates a new exception with a message describing the broken rule.</summary>
    /// <param name="message">A human-readable explanation of the rule that was broken.</param>
    public DomainException(string message) : base(message)
    {
    }
}
