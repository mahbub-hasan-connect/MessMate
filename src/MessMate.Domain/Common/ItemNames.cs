using System.Globalization;

namespace MessMate.Domain.Common;

/// <summary>
/// One spelling per bazar item, so "RICE", "rice" and " RicE " are counted as the same item
/// in totals and charts.
/// </summary>
public static class ItemNames
{
    /// <summary>
    /// The comparison key of a name: trimmed, inner spaces collapsed, lower case.
    /// Two names with the same key are the same item.
    /// </summary>
    public static string Key(string? name) => Clean(name).ToLowerInvariant();

    /// <summary>
    /// The display spelling of a brand-new name: trimmed, inner spaces collapsed and each
    /// word capitalised ("red CHILLI" → "Red Chilli").
    /// </summary>
    public static string Canonical(string? name)
    {
        var cleaned = Clean(name);
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(cleaned.ToLowerInvariant());
    }

    private static string Clean(string? name) =>
        string.Join(' ', (name ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
}
