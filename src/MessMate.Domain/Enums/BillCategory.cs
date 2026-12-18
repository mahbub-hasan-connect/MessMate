namespace MessMate.Domain.Enums;

/// <summary>Kinds of shared bills (flat rent included), kept apart from the meal (bazar) account.</summary>
public enum BillCategory
{
    /// <summary>Electricity bill.</summary>
    Electricity = 0,

    /// <summary>Gas bill (line or cylinder).</summary>
    Gas = 1,

    /// <summary>Water bill.</summary>
    Water = 2,

    /// <summary>Internet / Wi-Fi bill.</summary>
    Internet = 3,

    /// <summary>The cook's (bua's) salary.</summary>
    Cook = 4,

    /// <summary>Eid bonus for the cook or other staff.</summary>
    EidBonus = 5,

    /// <summary>Anything else shared, e.g. cleaning supplies or repairs.</summary>
    Miscellaneous = 6,

    /// <summary>The flat's (house) rent. Often split unequally: a master bed with an attached bath pays more.</summary>
    Rent = 7,

    /// <summary>A bill the manager names, e.g. "Cleaning" or "Security". Its name is in <c>Bill.CustomName</c>.</summary>
    Custom = 8
}
