namespace MessMate.Domain.Enums;

/// <summary>The parts of the mess a member can be given edit rights to (FR-PERM-03).</summary>
public enum PermissionArea
{
    /// <summary>Editing the meal board for past dates or for other members.</summary>
    Meals = 0,

    /// <summary>Editing bazar (shopping) entries.</summary>
    Bazar = 1,

    /// <summary>Editing utility bills.</summary>
    Utility = 2
}
