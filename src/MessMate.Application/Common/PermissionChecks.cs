using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Enums;

namespace MessMate.Application.Common;

/// <summary>Shared helper for "does this member currently hold edit rights to this area?" (FR-PERM-03).</summary>
internal static class PermissionChecks
{
    /// <summary>True if the member has a granted, unexpired, unrevoked permission for the area.</summary>
    public static async Task<bool> HasActivePermissionAsync(
        this IEditPermissionRepository permissions,
        Guid messId,
        Guid messMemberId,
        PermissionArea area,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var all = await permissions.ListByMessAsync(messId, cancellationToken);
        return all.Any(p => p.MessMemberId == messMemberId && p.Area == area && p.IsActive(nowUtc));
    }
}
