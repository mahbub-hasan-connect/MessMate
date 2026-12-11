namespace MessMate.Domain.Enums;

/// <summary>The fixed bazar item categories (FR-BAZ-01).</summary>
public enum ItemCategory
{
    /// <summary>Potato, onion, tomato, leafy greens, ...</summary>
    Vegetables = 0,

    /// <summary>Chicken, beef, fish, eggs, ...</summary>
    FishAndMeat = 1,

    /// <summary>Salt, turmeric, chili, cumin, ...</summary>
    Spices = 2,

    /// <summary>Rice, lentils, oil, sugar, flour, ...</summary>
    Grocery = 3,

    /// <summary>Biscuits, puffed rice, bread, ...</summary>
    Snacks = 4,

    /// <summary>Gas, soap and anything else.</summary>
    Others = 5
}
