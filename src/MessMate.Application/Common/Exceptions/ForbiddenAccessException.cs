namespace MessMate.Application.Common.Exceptions;

/// <summary>
/// Thrown when a signed-in user tries something their role does not allow
/// (for example, a regular member approving an application).
/// The API turns this into a 403 Forbidden response.
/// </summary>
/// <remarks>
/// Why check here and not only in controllers: mess roles are per mess, stored in
/// the database, so only the Application layer (which loads the mess) can decide.
/// It also means every client — web, mobile, tests — gets the same protection.
/// </remarks>
/// <param name="message">A clear, user-facing reason.</param>
public sealed class ForbiddenAccessException(string message) : Exception(message);
