namespace QCFood.Models;

/// <summary>
/// Which meal a log entry belongs to. Three periods only: late eating is Dinner.
/// Values are persisted by number, so existing rows must keep their meaning
/// (the old Snacks = 3 is migrated to Dinner by QcDatabase).
/// </summary>
public enum MealCategory
{
    Breakfast = 0,
    Lunch = 1,
    Dinner = 2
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