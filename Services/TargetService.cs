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
    /// Upserts today's row from the current settings. Called when a target is saved
    /// and once at startup, so today always has a stored snapshot.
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

            return;
        }

        row.EnergyKj = _settings.EnergyTargetKj;
        row.ProteinG = _settings.ProteinTargetG;
        row.FatG = _settings.FatTargetG;
        row.CarbsG = _settings.CarbsTargetG;

        await Db.UpdateAsync(row);
    }

    /// <summary>The goals for one day, falling back to current settings if none stored.</summary>
    public async Task<DailyTargets> GetForDayAsync(DateTime day)
    {
        var row = await Db.Table<DailyTarget>()
            .FirstOrDefaultAsync(t => t.Date == day.Date);

        if (row is not null)
            return new DailyTargets(row.EnergyKj, row.ProteinG, row.FatG, row.CarbsG);

        return new DailyTargets(
            _settings.EnergyTargetKj,
            _settings.ProteinTargetG,
            _settings.FatTargetG,
            _settings.CarbsTargetG);
    }

    /// <summary>Goals for every day in a range, in one pass.</summary>
    public async Task<Dictionary<DateTime, DailyTargets>> GetRangeAsync(DateTime start, int days)
    {
        var from = start.Date;
        var to = from.AddDays(days);

        var rows = await Db.Table<DailyTarget>()
            .Where(t => t.Date >= from && t.Date < to)
            .ToListAsync();

        var fallback = new DailyTargets(
            _settings.EnergyTargetKj,
            _settings.ProteinTargetG,
            _settings.FatTargetG,
            _settings.CarbsTargetG);

        var result = new Dictionary<DateTime, DailyTargets>();

        for (var i = 0; i < days; i++)
        {
            var day = from.AddDays(i);
            var match = rows.FirstOrDefault(r => r.Date.Date == day);

            result[day] = match is null
                ? fallback
                : new DailyTargets(match.EnergyKj, match.ProteinG, match.FatG, match.CarbsG);
        }

        return result;
    }

    /// <summary>Removes the seeded demo goals, leaving real ones untouched.</summary>
    public async Task<int> DeleteDemoTargetsAsync() =>
        await Db.ExecuteAsync("DELETE FROM DailyTarget WHERE IsDemo = 1");
}