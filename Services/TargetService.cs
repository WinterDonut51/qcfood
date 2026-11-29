using QCFood.Data;
using QCFood.Models;
using SQLite;

namespace QCFood.Services;

/// <summary>
/// Reads and writes the goals that applied on a given day. Saving a target only
/// affects today onwards, so a past week keeps the line it had at the time.
/// </summary>
public sealed class TargetService
{
    private static SQLiteAsyncConnection Db => QcDatabase.Instance.Connection;

    private readonly AppSettings _settings = AppSettings.Instance;

    /// <summary>
    /// Upserts today's row from the current settings. Called when a target is
    /// saved and once at startup, so today always has a stored snapshot.
    /// </summary>
    public async Task SaveTodayAsync()
    {
        var today = DateTime.Today;

        var row = await Db.Table<DailyTarget>().FirstOrDefaultAsync(t => t.Date == today);

        if (row is null)
        {
            await Db.InsertAsync(new DailyTarget
            {
                Date = today,
                EnergyKj = _settings.EnergyTargetKj,
                ProteinG = _settings.ProteinTargetG,
                FatG = _settings.FatTargetG,
                CarbsG = _settings.CarbsTargetG
            });

            DataStore.Invalidate();

            return;
        }

        var changed =
            Math.Abs(row.EnergyKj - _settings.EnergyTargetKj) > 0.001 ||
            Math.Abs(row.ProteinG - _settings.ProteinTargetG) > 0.001 ||
            Math.Abs(row.FatG - _settings.FatTargetG) > 0.001 ||
            Math.Abs(row.CarbsG - _settings.CarbsTargetG) > 0.001;

        if (!changed) return;

        row.EnergyKj = _settings.EnergyTargetKj;
        row.ProteinG = _settings.ProteinTargetG;
        row.FatG = _settings.FatTargetG;
        row.CarbsG = _settings.CarbsTargetG;

        await Db.UpdateAsync(row);

        DataStore.Invalidate();
    }

    /// <summary>The goals for one day, falling back to current settings if none stored.</summary>
    public async Task<DailyTargets> GetForDayAsync(DateTime day)
    {
        var row = await Db.Table<DailyTarget>().FirstOrDefaultAsync(t => t.Date == day.Date);

        if (row is not null)
        {
            return new DailyTargets(row.EnergyKj, row.ProteinG, row.FatG, row.CarbsG);
        }

        return new DailyTargets(
            _settings.EnergyTargetKj,
            _settings.ProteinTargetG,
            _settings.FatTargetG,
            _settings.CarbsTargetG);
    }

    /// <summary>Goals for every day in a range, in one pass.</summary>
    public async Task<Dictionary<DateTime, DailyTargets>> GetRangeAsync(DateTime start, int days)
    {
        if (DataStore.TryGetRangeGoals(start, days, out var cached))
        {
            return cached;
        }

        var from = start.Date;
        var to = from.AddDays(days);

        var rows = await Db.Table<DailyTarget>()
            .Where(t => t.Date >= from && t.Date < to)
            .ToListAsync();

        // Indexed lookup. The previous version scanned the whole set per day.
        var stored = new Dictionary<DateTime, DailyTarget>();

        foreach (var row in rows)
        {
            stored[row.Date.Date] = row;
        }

        var fallback = new DailyTargets(
            _settings.EnergyTargetKj,
            _settings.ProteinTargetG,
            _settings.FatTargetG,
            _settings.CarbsTargetG);

        var result = new Dictionary<DateTime, DailyTargets>();

        for (var i = 0; i < days; i++)
        {
            var day = from.AddDays(i);

            result[day] = stored.TryGetValue(day, out var match)
                ? new DailyTargets(match.EnergyKj, match.ProteinG, match.FatG, match.CarbsG)
                : fallback;
        }

        DataStore.SetRangeGoals(start, days, result);

        return result;
    }

    /// <summary>Removes the seeded demo goals, leaving real ones untouched.</summary>
    public async Task<int> DeleteDemoTargetsAsync()
    {
        var removed = await Db.ExecuteAsync("DELETE FROM DailyTarget WHERE IsDemo = 1");

        DataStore.Invalidate();

        return removed;
    }
}