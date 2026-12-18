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
    /// The first three digits of Bangladeshi mobile numbers from licensed operators:
    /// 013 and 017 Grameenphone, 014 and 019 Banglalink, 015 Teletalk, 016 Airtel, 018 Robi.
    /// </summary>
    public static readonly IReadOnlyList<string> MobilePrefixes = ["013", "014", "015", "016", "017", "018", "019"];

    /// <summary>
    /// Ensures a Bangladeshi mobile number: exactly 11 digits that start with a licensed
    /// operator's code (see <see cref="MobilePrefixes"/>). Spaces and '-' are ignored and removed,
    /// so "017-1234 5678" is stored as "01712345678".
    /// </summary>
    public static string Phone(string? value, string fieldName)
    {
        var phone = new string(Required(value, fieldName, maxLength: 20).Where(c => c is not (' ' or '-')).ToArray());

        if (!phone.All(char.IsAsciiDigit) || phone.Length != 11)
        {
            throw new DomainException($"{fieldName} must be exactly 11 digits, e.g. 01712345678.");
        }

        if (!MobilePrefixes.Contains(phone[..3]))
        {
            throw new DomainException($"{fieldName} must start with {string.Join(", ", MobilePrefixes)}.");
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
