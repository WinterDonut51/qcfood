using QCFood.Models;

namespace QCFood.Services;

/// <summary>
/// Process-wide memo for the read queries the tabs repeat on every visit.
/// Every mutation bumps a version counter, and a cached entry is only served
/// while its version still matches, so nothing outlives the write that
/// changed it. Pages may read Version directly: if it is unchanged since they
/// last built their views, rebuilding would produce an identical result.
/// </summary>
public static class DataStore
{
    private static readonly object Gate = new();

    private static int _version;

    private static readonly Dictionary<(DateTime Start, int Days), (int Version, Dictionary<DateTime, NutritionTotals> Value)>
        RangeTotals = new();

    private static readonly Dictionary<(DateTime Start, int Days), (int Version, Dictionary<DateTime, DailyTargets> Value)>
        RangeGoals = new();

    private static readonly Dictionary<(DateTime Start, int Days), (int Version, Dictionary<DateTime, List<FoodLogEntry>> Value)>
        RangeEntries = new();

    private static (int Version, List<FoodItem>? Value) _foods;
    private static (int Version, HashSet<int>? Value) _foodIds;
    private static (int Version, List<Category>? Value) _categories;
    private static (int Version, Dictionary<int, double>? Value) _servingMap;
    private static (int Version, Dictionary<int, int>? Value) _categoryUsage;

    /// <summary>Cache generation. Changes on every write.</summary>
    public static int Version
    {
        get
        {
            lock (Gate)
            {
                return _version;
            }
        }
    }

    /// <summary>Call after any insert, update or delete.</summary>
    public static void Invalidate()
    {
        lock (Gate)
        {
            _version++;
        }
    }

    public static bool TryGetRangeTotals(DateTime start, int days, out Dictionary<DateTime, NutritionTotals> value)
    {
        var key = (start.Date, days);

        lock (Gate)
        {
            if (RangeTotals.TryGetValue(key, out var hit) && hit.Version == _version)
            {
                value = hit.Value;
                return true;
            }
        }

        value = null!;
        return false;
    }

    public static void SetRangeTotals(DateTime start, int days, Dictionary<DateTime, NutritionTotals> value)
    {
        var key = (start.Date, days);

        lock (Gate)
        {
            if (RangeTotals.Count > 24) RangeTotals.Clear();
            RangeTotals[key] = (_version, value);
        }
    }

    public static bool TryGetRangeGoals(DateTime start, int days, out Dictionary<DateTime, DailyTargets> value)
    {
        var key = (start.Date, days);

        lock (Gate)
        {
            if (RangeGoals.TryGetValue(key, out var hit) && hit.Version == _version)
            {
                value = hit.Value;
                return true;
            }
        }

        value = null!;
        return false;
    }

    public static void SetRangeGoals(DateTime start, int days, Dictionary<DateTime, DailyTargets> value)
    {
        var key = (start.Date, days);

        lock (Gate)
        {
            if (RangeGoals.Count > 24) RangeGoals.Clear();
            RangeGoals[key] = (_version, value);
        }
    }

    public static bool TryGetRangeEntries(DateTime start, int days, out Dictionary<DateTime, List<FoodLogEntry>> value)
    {
        var key = (start.Date, days);

        lock (Gate)
        {
            if (RangeEntries.TryGetValue(key, out var hit) && hit.Version == _version)
            {
                value = hit.Value;
                return true;
            }
        }

        value = null!;
        return false;
    }

    public static void SetRangeEntries(DateTime start, int days, Dictionary<DateTime, List<FoodLogEntry>> value)
    {
        var key = (start.Date, days);

        lock (Gate)
        {
            if (RangeEntries.Count > 8) RangeEntries.Clear();
            RangeEntries[key] = (_version, value);
        }
    }

    public static bool TryGetFoods(out List<FoodItem> value)
    {
        lock (Gate)
        {
            if (_foods.Value is { } cached && _foods.Version == _version)
            {
                value = cached;
                return true;
            }
        }

        value = null!;
        return false;
    }

    public static void SetFoods(List<FoodItem> value)
    {
        lock (Gate) { _foods = (_version, value); }
    }

    public static bool TryGetFoodIds(out HashSet<int> value)
    {
        lock (Gate)
        {
            if (_foodIds.Value is { } cached && _foodIds.Version == _version)
            {
                value = cached;
                return true;
            }
        }

        value = null!;
        return false;
    }

    public static void SetFoodIds(HashSet<int> value)
    {
        lock (Gate) { _foodIds = (_version, value); }
    }

    public static bool TryGetCategories(out List<Category> value)
    {
        lock (Gate)
        {
            if (_categories.Value is { } cached && _categories.Version == _version)
            {
                value = cached;
                return true;
            }
        }

        value = null!;
        return false;
    }

    public static void SetCategories(List<Category> value)
    {
        lock (Gate) { _categories = (_version, value); }
    }

    public static bool TryGetServingMap(out Dictionary<int, double> value)
    {
        lock (Gate)
        {
            if (_servingMap.Value is { } cached && _servingMap.Version == _version)
            {
                value = cached;
                return true;
            }
        }

        value = null!;
        return false;
    }

    public static void SetServingMap(Dictionary<int, double> value)
    {
        lock (Gate) { _servingMap = (_version, value); }
    }

    public static bool TryGetCategoryUsage(out Dictionary<int, int> value)
    {
        lock (Gate)
        {
            if (_categoryUsage.Value is { } cached && _categoryUsage.Version == _version)
            {
                value = cached;
                return true;
            }
        }

        value = null!;
        return false;
    }

    public static void SetCategoryUsage(Dictionary<int, int> value)
    {
        lock (Gate) { _categoryUsage = (_version, value); }
    }
}