namespace MessMate.Domain.Enums;

/// <summary>
/// Units a bazar quantity can be entered in. Kg, Litre, Piece and Dozen are also
/// "base units" that items are tracked in; Gram and Millilitre are converted (FR-BAZ-06).
/// </summary>
public enum MeasureUnit
{
    /// <summary>Kilogram (base unit).</summary>
    Kg = 0,

    /// <summary>Gram — converted to kg.</summary>
    Gram = 1,

    /// <summary>Litre (base unit).</summary>
    Litre = 2,

    /// <summary>Millilitre — converted to litres.</summary>
    Millilitre = 3,

    /// <summary>Single piece (base unit).</summary>
    Piece = 4,

    /// <summary>Dozen = 12 pieces (base unit).</summary>
    Dozen = 5
}
