namespace MessMate.Domain.Common;

/// <summary>
/// Small helpers that validate input inside entities and throw a
/// <see cref="DomainException"/> with a clear message when a value is invalid.
/// </summary>
/// <remarks>
/// Centralising these checks keeps entity methods short and makes every
/// validation message consistent.
/// </remarks>
internal static class Guard
{
    /// <summary>Ensures a text value is present and not longer than <paramref name="maxLength"/>.</summary>
    /// <returns>The value with surrounding spaces removed.</returns>
    public static string Required(string? value, string fieldName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{fieldName} is required.");
        }

        return MaxLength(value.Trim(), fieldName, maxLength);
    }

    /// <summary>Ensures an optional text value is not longer than <paramref name="maxLength"/>.</summary>
    /// <returns>The trimmed value, or <c>null</c> when the input is empty.</returns>
    public static string? Optional(string? value, string fieldName, int maxLength)
    {
        return string.IsNullOrWhiteSpace(value) ? null : MaxLength(value.Trim(), fieldName, maxLength);
    }

    /// <summary>Ensures a money amount is zero or positive.</summary>
    public static decimal NotNegative(decimal value, string fieldName)
    {
        if (value < 0)
        {
            throw new DomainException($"{fieldName} cannot be negative.");
        }

        return value;
    }

    /// <summary>
    /// Ensures a phone number contains only digits, spaces, '+' or '-'
    /// and has between 6 and 20 characters.
    /// </summary>
    public static string Phone(string? value, string fieldName)
    {
        var phone = Required(value, fieldName, maxLength: 20);

        var hasOnlyAllowedCharacters = phone.All(c => char.IsDigit(c) || c is '+' or '-' or ' ');
        if (!hasOnlyAllowedCharacters || phone.Length < 6)
        {
            throw new DomainException($"{fieldName} is not a valid phone number.");
        }

        return phone;
    }

    private static string MaxLength(string value, string fieldName, int maxLength)
    {
        if (value.Length > maxLength)
        {
            throw new DomainException($"{fieldName} must be at most {maxLength} characters.");
        }

        return value;
    }
}
