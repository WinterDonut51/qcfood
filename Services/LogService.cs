using QCFood.Data;
using QCFood.Models;
using SQLite;

namespace QCFood.Services;

public sealed class LogService
{
    private static SQLiteAsyncConnection Db => QcDatabase.Instance.Connection;

    public async Task<FoodLogEntry> LogFoodAsync(
        FoodItem food,
        double grams,
        double quantity,
        bool weighedCooked,
        MealCategory meal,
        DateTime? when = null,
        bool isModifiedRecipe = false)
    {
        var timestamp = when ?? DateTime.Now;
        var servings = quantity <= 0 ? 1 : quantity;
        var totals = food.NutritionFor(grams, weighedCooked);

        var entry = new FoodLogEntry
        {
            FoodItemId = food.Id,
            SnapshotName = food.DisplayName,
            Timestamp = timestamp,
            MealCategory = meal,
            ConsumedGrams = grams,
            Quantity = servings,
            MeasuredInMl = food.UsesMillilitres,
            IsCooked = weighedCooked,
            CalculatedKj = totals.Kj,
            CalculatedProtein = totals.Protein,
            CalculatedFat = totals.Fat,
            CalculatedCarbs = totals.Carbs,
            IsModifiedRecipe = isModifiedRecipe
        };

        await Db.InsertAsync(entry);

        food.LastConsumedGrams = grams / servings;
        food.LastConsumedQuantity = servings;
        food.LastUsedUtc = DateTime.UtcNow;

        await Db.UpdateAsync(food);

        DataStore.Invalidate();

        return entry;
    }

    /// <summary>Most common per-serving amount for one ingredient.</summary>
    public async Task<double> GetMostCommonServingAsync(FoodItem food)
    {
        var fallback = food.LastConsumedGrams > 0
            ? food.LastConsumedGrams
            : (food.DefaultServingGrams > 0 ? food.DefaultServingGrams : 100);

        var rows = await Db.Table<FoodLogEntry>()
            .Where(e => e.FoodItemId == food.Id)
            .ToListAsync();

        if (rows.Count == 0) return fallback;

        var best = MostCommonIn(rows);

        return best ?? fallback;
    }

    /// <summary>
    /// Most common per-serving amount for every ingredient in one pass.
    /// Cached, because the library asks for this on every visit.
    /// </summary>
    public async Task<Dictionary<int, double>> GetMostCommonServingMapAsync()
    {
        if (DataStore.TryGetServingMap(out var cached))
        {
            return cached;
        }

        // Only the columns the calculation reads.
        var rows = await Db.QueryAsync<FoodLogEntry>(
            "SELECT Id, FoodItemId, ConsumedGrams, Quantity, Timestamp FROM FoodLogEntry WHERE FoodItemId IS NOT NULL");

        var result = new Dictionary<int, double>();

        foreach (var group in rows.Where(r => r.FoodItemId is not null)
                                  .GroupBy(r => r.FoodItemId!.Value))
        {
            var best = MostCommonIn(group.ToList());

            if (best is > 0)
            {
                result[group.Key] = best.Value;
            }
        }

        DataStore.SetServingMap(result);

        return result;
    }

    private static double? MostCommonIn(List<FoodLogEntry> rows)
    {
        var best = rows
            .Select(r =>
            {
                var servings = r.Quantity <= 0 ? 1 : r.Quantity;
                var perServing = r.ConsumedGrams / servings;

                return new { Amount = Math.Round(perServing / 5.0) * 5.0, r.Timestamp };
            })
            .Where(x => x.Amount > 0)
            .GroupBy(x => x.Amount)
            .Select(g => new { Amount = g.Key, Count = g.Count(), Last = g.Max(x => x.Timestamp) })
            .OrderByDescending(x => x.Count)
            .ThenByDescending(x => x.Last)
            .FirstOrDefault();

        return best?.Amount > 0 ? best.Amount : null;
    }

    public async Task<FoodLogEntry?> GetEntryAsync(int entryId)
    {
        return await Db.Table<FoodLogEntry>().FirstOrDefaultAsync(e => e.Id == entryId);
    }

    public async Task UpdateEntryAsync(FoodLogEntry entry)
    {
        await Db.UpdateAsync(entry);

        DataStore.Invalidate();
    }

    public async Task<List<FoodLogEntry>> GetDayEntriesAsync(DateTime day)
    {
        var start = day.Date;
        var end = start.AddDays(1);

        var rows = await Db.Table<FoodLogEntry>()
            .Where(e => e.Timestamp >= start && e.Timestamp < end)
            .ToListAsync();

        return rows.OrderBy(r => r.Timestamp).ToList();
    }

    public async Task<Dictionary<DateTime, List<FoodLogEntry>>> GetRangeEntriesAsync(
        DateTime start, int days)
    {
        if (DataStore.TryGetRangeEntries(start, days, out var cached))
        {
            return cached;
        }

        var from = start.Date;
        var to = from.AddDays(days);

        var rows = await Db.Table<FoodLogEntry>()
            .Where(e => e.Timestamp >= from && e.Timestamp < to)
            .ToListAsync();

        var result = new Dictionary<DateTime, List<FoodLogEntry>>();

        for (var i = 0; i < days; i++)
        {
            result[from.AddDays(i)] = new List<FoodLogEntry>();
        }

        foreach (var row in rows.OrderBy(r => r.Timestamp))
        {
            var day = row.Timestamp.Date;

            if (result.TryGetValue(day, out var list))
            {
                list.Add(row);
            }
        }

        DataStore.SetRangeEntries(start, days, result);

        return result;
    }

    public async Task<NutritionTotals> GetDayTotalsAsync(DateTime day)
    {
        var entries = await GetDayEntriesAsync(day);

        var totals = NutritionTotals.Zero;

        foreach (var e in entries)
        {
            totals += new NutritionTotals(
                e.CalculatedKj, e.CalculatedProtein, e.CalculatedFat, e.CalculatedCarbs);
        }

        return totals;
    }

    public async Task<Dictionary<DateTime, NutritionTotals>> GetRangeTotalsAsync(
        DateTime start, int days = 7)
    {
        if (DataStore.TryGetRangeTotals(start, days, out var cached))
        {
            return cached;
        }

        var from = start.Date;
        var to = from.AddDays(days);

        var rows = await Db.Table<FoodLogEntry>()
            .Where(e => e.Timestamp >= from && e.Timestamp < to)
            .ToListAsync();

        var result = new Dictionary<DateTime, NutritionTotals>();

        for (var i = 0; i < days; i++)
        {
            result[from.AddDays(i)] = NutritionTotals.Zero;
        }

        foreach (var entry in rows)
        {
            var day = entry.Timestamp.Date;

            if (!result.TryGetValue(day, out var existing))
            {
                continue;
            }

            result[day] = existing + new NutritionTotals(
                entry.CalculatedKj,
                entry.CalculatedProtein,
                entry.CalculatedFat,
                entry.CalculatedCarbs);
        }

        DataStore.SetRangeTotals(start, days, result);

        return result;
    }

    public async Task<HashSet<DateTime>> GetDaysWithDataAsync(DateTime from, DateTime to)
    {
        var start = from.Date;
        var end = to.Date;

        var rows = await Db.Table<FoodLogEntry>()
            .Where(e => e.Timestamp >= start && e.Timestamp < end)
            .ToListAsync();

        return rows.Select(r => r.Timestamp.Date).ToHashSet();
    }

    public async Task DeleteEntryAsync(int entryId)
    {
        await Db.DeleteAsync<FoodLogEntry>(entryId);

        DataStore.Invalidate();
    }

    public async Task<int> DeleteDemoEntriesAsync()
    {
        var removed = await Db.ExecuteAsync("DELETE FROM FoodLogEntry WHERE IsDemo = 1");

        DataStore.Invalidate();

        return removed;
    }

    public async Task<bool> CopyEntryToTodayAsync(int entryId)
    {
        var entry = await GetEntryAsync(entryId);

        if (entry is null) return false;

        var now = DateTime.Now;
        var timestamp = DateTime.Today + entry.Timestamp.TimeOfDay;

        if (timestamp > now) timestamp = now;

        await Db.InsertAsync(new FoodLogEntry
        {
            FoodItemId = entry.FoodItemId,
            RecipeId = entry.RecipeId,
            SnapshotName = entry.SnapshotName,
            Timestamp = timestamp,
            MealCategory = entry.MealCategory,
            ConsumedGrams = entry.ConsumedGrams,
            Quantity = entry.Quantity,
            MeasuredInMl = entry.MeasuredInMl,
            IsCooked = entry.IsCooked,
            CalculatedKj = entry.CalculatedKj,
            CalculatedProtein = entry.CalculatedProtein,
            CalculatedFat = entry.CalculatedFat,
            CalculatedCarbs = entry.CalculatedCarbs,
            IsModifiedRecipe = entry.IsModifiedRecipe
        });

        DataStore.Invalidate();

        return true;
    }

    public async Task<int> CopyMealAsync(MealCategory meal, DateTime fromDay, DateTime toDay)
    {
        var start = fromDay.Date;
        var end = start.AddDays(1);

        var source = await Db.Table<FoodLogEntry>()
            .Where(e => e.Timestamp >= start && e.Timestamp < end && e.MealCategory == meal)
            .ToListAsync();

        return await CloneAsync(source, start, toDay);
    }

    public async Task<int> CopyDayAsync(DateTime fromDay, DateTime toDay)
    {
        if (fromDay.Date == toDay.Date) return 0;

        var start = fromDay.Date;
        var end = start.AddDays(1);

        var source = await Db.Table<FoodLogEntry>()
            .Where(e => e.Timestamp >= start && e.Timestamp < end)
            .ToListAsync();

        return await CloneAsync(source, start, toDay);
    }

    private async Task<int> CloneAsync(
        List<FoodLogEntry> source, DateTime sourceStart, DateTime targetDay)
    {
        var copied = 0;

        foreach (var original in source)
        {
            await Db.InsertAsync(new FoodLogEntry
            {
                FoodItemId = original.FoodItemId,
                RecipeId = original.RecipeId,
                SnapshotName = original.SnapshotName,
                Timestamp = targetDay.Date + (original.Timestamp - sourceStart),
                MealCategory = original.MealCategory,
                ConsumedGrams = original.ConsumedGrams,
                Quantity = original.Quantity,
                MeasuredInMl = original.MeasuredInMl,
                IsCooked = original.IsCooked,
                CalculatedKj = original.CalculatedKj,
                CalculatedProtein = original.CalculatedProtein,
                CalculatedFat = original.CalculatedFat,
                CalculatedCarbs = original.CalculatedCarbs,
                IsModifiedRecipe = original.IsModifiedRecipe
            });

            copied++;
        }

        if (copied > 0)
        {
            DataStore.Invalidate();
        }

        return copied;
    }
}