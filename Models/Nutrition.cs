namespace QCFood.Models;

/// <summary>
/// Which meal a log entry belongs to. Four meals (owner 2026-12-03): Snacks came back
/// after Dinner. Values are persisted by number. Schema 2 moved the old Snacks = 3 rows
/// to Dinner; they stay there (they cannot be told apart). The clock never picks Snacks:
/// AppSettings.MealFor returns Breakfast, Lunch or Dinner only.
/// </summary>
public enum MealCategory
{
    Breakfast = 0,
    Lunch = 1,
    Dinner = 2,
    Snacks = 3
}

public static class Meals
{
    public static readonly MealCategory[] All =
        { MealCategory.Breakfast, MealCategory.Lunch, MealCategory.Dinner, MealCategory.Snacks };

    /// <summary>The app icon for a meal: 628 cup, 629 sun, 630 moon, 657 biscuit.</summary>
    public static int Icon(MealCategory meal) => meal switch
    {
        MealCategory.Breakfast => 628,
        MealCategory.Lunch => 629,
        MealCategory.Dinner => 630,
        _ => 657
    };
}

/// <summary>
/// What the per-100 g figures on a FoodItem describe.
/// Australian NIPs normally state "per 100 g as sold", which for mince
/// and chicken is the raw weight - so that is the default.
/// </summary>
public enum NutritionBasis
{
    Per100gAsSold = 0,
    Per100gRaw = 1,
    Per100gCooked = 2
}

/// <summary>A set of nutrition figures. Immutable, cheap to add together.</summary>
public readonly record struct NutritionTotals(double Kj, double Protein, double Fat, double Carbs)
{
    public static NutritionTotals Zero => new(0, 0, 0, 0);

    public static NutritionTotals operator +(NutritionTotals a, NutritionTotals b) =>
        new(a.Kj + b.Kj,
            a.Protein + b.Protein,
            a.Fat + b.Fat,
            a.Carbs + b.Carbs);
}