namespace MessMate.Application.Common.Exceptions;

/// <summary>
/// Thrown when a requested resource (a mess, a join code) does not exist.
/// The API turns this into a 404 Not Found response.
/// </summary>
/// <param name="message">A clear, user-facing description of what was not found.</param>
public sealed class NotFoundException(string message) : Exception(message);
