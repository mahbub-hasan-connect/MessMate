namespace MessMate.Domain.Enums;

/// <summary>The role a person plays inside a mess.</summary>
public enum MemberRole
{
    /// <summary>A regular resident: logs own meals, views shared accounts.</summary>
    Member = 0,

    /// <summary>The single administrator of the mess (FR-PERM-01).</summary>
    Manager = 1
}
