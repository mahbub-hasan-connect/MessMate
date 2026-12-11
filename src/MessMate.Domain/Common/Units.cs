using MessMate.Domain.Enums;

namespace MessMate.Domain.Common;

/// <summary>Converts entered quantities to an item's base unit (FR-BAZ-06), e.g. 500 g → 0.5 kg.</summary>
public static class Units
{
    /// <summary>True for the units items are tracked in: kg, litre, piece, dozen.</summary>
    public static bool IsBaseUnit(MeasureUnit unit) =>
        unit is MeasureUnit.Kg or MeasureUnit.Litre or MeasureUnit.Piece or MeasureUnit.Dozen;

    /// <summary>The base unit a unit belongs to (Gram → Kg, Millilitre → Litre, others unchanged).</summary>
    public static MeasureUnit BaseOf(MeasureUnit unit) => unit switch
    {
        MeasureUnit.Gram => MeasureUnit.Kg,
        MeasureUnit.Millilitre => MeasureUnit.Litre,
        _ => unit
    };

    /// <summary>Converts <paramref name="quantity"/> from <paramref name="unit"/> into <paramref name="baseUnit"/>.</summary>
    /// <exception cref="DomainException">When the units cannot be converted (e.g. litres into kg).</exception>
    public static decimal ToBase(decimal quantity, MeasureUnit unit, MeasureUnit baseUnit)
    {
        var factor = (unit, baseUnit) switch
        {
            _ when unit == baseUnit => 1m,
            (MeasureUnit.Gram, MeasureUnit.Kg) => 0.001m,
            (MeasureUnit.Millilitre, MeasureUnit.Litre) => 0.001m,
            (MeasureUnit.Piece, MeasureUnit.Dozen) => 1m / 12m,
            (MeasureUnit.Dozen, MeasureUnit.Piece) => 12m,
            _ => throw new DomainException($"Cannot convert {unit} to {baseUnit} for this item.")
        };

        return Math.Round(quantity * factor, 4);
    }
}
