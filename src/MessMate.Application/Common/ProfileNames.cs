using MessMate.Application.Common.Interfaces;

namespace MessMate.Application.Common;

/// <summary>Looks up display names for a set of users in one database call.</summary>
internal static class ProfileNames
{
    /// <summary>Shown when a user has not submitted their profile.</summary>
    public const string Missing = "(profile not submitted)";

    /// <summary>Returns a user id → full name map; users without a profile map to <see cref="Missing"/>.</summary>
    public static async Task<Dictionary<Guid, string>> GetNamesAsync(
        this IMemberProfileRepository repository,
        IEnumerable<Guid> userIds,
        CancellationToken cancellationToken)
    {
        var ids = userIds.Distinct().ToList();
        var profiles = await repository.FindByUserIdsAsync(ids, cancellationToken);
        var names = profiles.ToDictionary(p => p.UserId, p => p.FullName);

        return ids.ToDictionary(id => id, id => names.GetValueOrDefault(id, Missing));
    }
}
