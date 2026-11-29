using SQLite;

namespace QCFood.Models;

[Table("Category")]
public class Category
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
    public string ColourHex { get; set; } = "#0072CE";
    public int SortOrder { get; set; }
    public bool IsSystem { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

[Table("FoodCategoryMap")]
public class FoodCategoryMap
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public int FoodItemId { get; set; }
    public int CategoryId { get; set; }
}

[Table("Recipe")]
public class Recipe
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? LocalThumbnailPath { get; set; }
    public double DefaultServingGrams { get; set; } = 100;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastUsedUtc { get; set; } = DateTime.UtcNow;
}

[Table("RecipeIngredient")]
public class RecipeIngredient
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public int RecipeId { get; set; }
    public int FoodItemId { get; set; }
    public double Grams { get; set; } = 100;
    public bool IsCooked { get; set; }
    public int SortOrder { get; set; }
}

[Table("SchemaInfo")]
public class SchemaInfo
{
    [PrimaryKey]
    public int Id { get; set; } = 1;

    public int Version { get; set; }
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// The goals that applied on a given day. Written the moment a target is saved,
/// so history keeps the goal it had at the time rather than the current one.
/// </summary>
[Table("DailyTarget")]
public class DailyTarget
{
    [PrimaryKey]
    public DateTime Date { get; set; }

    public double EnergyKj { get; set; }
    public double ProteinG { get; set; }
    public double FatG { get; set; }
    public double CarbsG { get; set; }

    /// <summary>Set on seeded sample goals so they can be removed in one go.</summary>
    public bool IsDemo { get; set; }
}

/// <summary>A day's four goals. Immutable value, cheap to pass around.</summary>
public readonly record struct DailyTargets(double EnergyKj, double ProteinG, double FatG, double CarbsG)
{
    public static DailyTargets Empty => new(0, 0, 0, 0);
}