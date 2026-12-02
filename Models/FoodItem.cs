using SQLite;

namespace QCFood.Models;

[Table("FoodItem")]
public class FoodItem
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;

    // ---- The four graphed metrics (per 100 g / 100 mL) ----
    public double EnergyKj { get; set; }
    public double ProteinGrams { get; set; }
    public double FatTotalGrams { get; set; }
    public double CarbsTotalGrams { get; set; }

    // ---- Australian NIP fields: stored, but hidden from the main UI ----
    public double FatSaturatedGrams { get; set; }
    public double SugarsGrams { get; set; }
    public double DietaryFibreGrams { get; set; }
    public double SodiumMg { get; set; }

    // ---- Usage metadata ----
    public double DefaultServingGrams { get; set; } = 100;
    public double LastConsumedGrams { get; set; } = 100;
    public double LastConsumedQuantity { get; set; } = 1;

    /// <summary>
    /// True for liquids, where the panel reads per 100 mL rather than per 100 g.
    /// Purely a display distinction - the arithmetic is identical.
    /// </summary>
    public bool UsesMillilitres { get; set; }

    /// <summary>
    /// Nutrient density gained when water is driven off during cooking.
    /// 1.3 suits roast chicken; rice and pasta need ~2.5-3.0; bacon is below 1.0.
    /// </summary>
    public double CookedFactor { get; set; } = 1.3;

    public NutritionBasis Basis { get; set; } = NutritionBasis.Per100gAsSold;

    /// <summary>Absolute path under FileSystem.AppDataDirectory. Works fully offline.</summary>
    public string? LocalThumbnailPath { get; set; }

    public bool IsRecipe { get; set; }

    /// <summary>
    /// Food icon number (701-800). 0 = automatic: the icon is guessed from the name each
    /// time it is drawn (FoodIcons.Guess), so it follows a rename until the owner picks one.
    /// Added in schema 8; existing rows read 0.
    /// </summary>
    public int IconId { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastUsedUtc { get; set; } = DateTime.UtcNow;

    [Ignore]
    public string UnitLabel => UsesMillilitres ? "ml" : "g";

    [Ignore]
    public string DisplayName =>
        string.IsNullOrWhiteSpace(Brand) ? Name : $"{Name} · {Brand}";

    /// <summary>
    /// Nutrition for a weighed portion.
    /// <paramref name="weighedCooked"/> means the scales say cooked weight while the
    /// stored figures describe raw - so the nutrients are scaled up by CookedFactor.
    /// </summary>
    public NutritionTotals NutritionFor(double grams, bool weighedCooked)
    {
        var factor = weighedCooked
            ? (Basis == NutritionBasis.Per100gCooked ? 1.0 : CookedFactor)
            : (Basis == NutritionBasis.Per100gCooked ? 1.0 / Math.Max(CookedFactor, 0.05) : 1.0);

        var hundreds = grams / 100.0;

        return new NutritionTotals(
            EnergyKj * hundreds * factor,
            ProteinGrams * hundreds * factor,
            FatTotalGrams * hundreds * factor,
            CarbsTotalGrams * hundreds * factor);
    }
}