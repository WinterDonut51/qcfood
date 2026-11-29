using SQLite;

namespace QCFood.Models;

[Table("FoodLogEntry")]
public class FoodLogEntry
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public int? FoodItemId { get; set; }
    public int? RecipeId { get; set; }

    public string SnapshotName { get; set; } = string.Empty;

    public DateTime Timestamp { get; set; } = DateTime.Now;
    public MealCategory MealCategory { get; set; }

    public double ConsumedGrams { get; set; }
    public double Quantity { get; set; } = 1;
    public bool MeasuredInMl { get; set; }
    public bool IsCooked { get; set; }

    public double CalculatedKj { get; set; }
    public double CalculatedProtein { get; set; }
    public double CalculatedFat { get; set; }
    public double CalculatedCarbs { get; set; }

    public bool IsModifiedRecipe { get; set; }

    /// <summary>Set on seeded sample history so it can be deleted in one tap.</summary>
    public bool IsDemo { get; set; }
}