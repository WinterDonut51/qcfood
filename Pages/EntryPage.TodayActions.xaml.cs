using QCFood.Models;
using QCFood.Resources.Styles;
using QCFood.Services;
using QCFood.ViewModels;
using RoundRectangle = Microsoft.Maui.Controls.Shapes.RoundRectangle;

namespace QCFood.Pages;

// Today actions after exchange/Today.png: meal chips, search, copy-yesterday and the
// Edit / Copy link at the end of each row.
public partial class EntryPage
{
    private Dictionary<int, FoodItem> _foodsById = new();

    private void PaintMealChips()
    {
        MealChipHost.Children.Clear();
        var current = _settings.MealFor(DateTime.Now);

        foreach (var meal in new[] { MealCategory.Breakfast, MealCategory.Lunch, MealCategory.Dinner })
        {
            var on = _viewDate.Date == DateTime.Today && meal == current;
            var chip = new Border
            {
                AutomationId = $"D1.meal.{meal}",
                Padding = new Thickness(16, 7),
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 20 },
                BackgroundColor = on ? QcPalette.Accent : QcPalette.Track,
                Content = new Label { Text = meal.ToString(), FontSize = 15, TextColor = on ? Colors.White : QcPalette.Ink }
            };

            var m = meal;
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await AddToMealAsync(m);
            chip.GestureRecognizers.Add(tap);

            MealChipHost.Children.Add(chip);
        }
    }

    /// <summary>A meal chip adds food to that meal, the same as the meal's round + button.</summary>
    private async Task AddToMealAsync(MealCategory meal)
    {
        if (SortMode != EntrySortMode.None) return;
        InsertContext.Set(meal, _viewDate);
        await Shell.Current.GoToAsync("//library");
    }

    private async void OnTodaySearchTapped(object sender, TappedEventArgs e)
    {
        InsertContext.Set(_settings.MealFor(DateTime.Now), _viewDate);
        await Shell.Current.GoToAsync("//library?sheet=search");
    }

    /// <summary>"Edit" opens the entry; on a past day the link reads "Copy" (to today).</summary>
    private void OnRowActionTapped(object sender, TappedEventArgs e)
    {
        if (sender is not BindableObject { BindingContext: LogRow row }) return;

        if (row.CanCopy) OnCopyRowTapped(sender, e);
        else OnLogRowTapped(sender, e);
    }

    /// <summary>Copies yesterday's entries for this meal onto the day being viewed.</summary>
    private async void OnCopyYesterdayTapped(object sender, TappedEventArgs e)
    {
        if (sender is not BindableObject { BindingContext: MealSection section }) return;

        try
        {
            var day = _viewDate.Date;
            var source = (await _log.GetDayEntriesAsync(day.AddDays(-1)))
                .Where(x => x.MealCategory == section.Meal)
                .ToList();

            if (source.Count == 0) return;

            var added = new List<FoodLogEntry>();
            foreach (var entry in source)
            {
                var copy = CopyOf(entry, day);
                await QCFood.Data.QcDatabase.Instance.Connection.InsertAsync(copy);
                added.Add(copy);
            }

            QCFood.Services.DataStore.Invalidate();
            _dayCache.Remove(day);
            await RefreshAsync();
            _tabs.Undo.Show($"Copied {added.Count} item{(added.Count == 1 ? "" : "s")}", () => RemoveEntriesAsync(added, day));
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Could not copy", ex.Message, "OK");
        }
    }

    /// <summary>Undo for a copy: removes the rows that were just added.</summary>
    private async Task RemoveEntriesAsync(IEnumerable<FoodLogEntry> entries, DateTime day)
    {
        foreach (var e in entries) await _log.DeleteEntryAsync(e.Id);
        _dayCache.Remove(day.Date);
        await RefreshAsync();
    }

    /// <summary>Undo for a delete: puts the rows back as they were (new ids).</summary>
    private async Task RestoreEntriesAsync(IEnumerable<FoodLogEntry> entries)
    {
        foreach (var e in entries)
        {
            e.Id = 0;
            await QCFood.Data.QcDatabase.Instance.Connection.InsertAsync(e);
            _dayCache.Remove(e.Timestamp.Date);
        }
        QCFood.Services.DataStore.Invalidate();
        await RefreshAsync();
    }

    /// <summary>Past day: the inline + copies the row's entries to today, Undo bar "Copied to today".</summary>
    private async void OnCopyRowTapped(object sender, TappedEventArgs e)
    {
        if (sender is not BindableObject { BindingContext: LogRow row } || row.Entries.Count == 0) return;

        try
        {
            var today = DateTime.Today;
            var added = new List<FoodLogEntry>();
            foreach (var entry in row.Entries)
            {
                var copy = CopyOf(entry, today);
                copy.Timestamp = DateTime.Now;
                await QCFood.Data.QcDatabase.Instance.Connection.InsertAsync(copy);
                added.Add(copy);
            }

            QCFood.Services.DataStore.Invalidate();
            _dayCache.Remove(today);
            await RefreshAsync();
            _tabs.Undo.Show("Copied to today", () => RemoveEntriesAsync(added, today));
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Could not copy", ex.Message, "OK");
        }
    }

    private static FoodLogEntry CopyOf(FoodLogEntry e, DateTime day) => new()
    {
        FoodItemId = e.FoodItemId,
        RecipeId = e.RecipeId,
        SnapshotName = e.SnapshotName,
        Timestamp = day.Add(e.Timestamp.TimeOfDay),
        MealCategory = e.MealCategory,
        ConsumedGrams = e.ConsumedGrams,
        Quantity = e.Quantity,
        MeasuredInMl = e.MeasuredInMl,
        IsCooked = e.IsCooked,
        CalculatedKj = e.CalculatedKj,
        CalculatedProtein = e.CalculatedProtein,
        CalculatedFat = e.CalculatedFat,
        CalculatedCarbs = e.CalculatedCarbs,
        IsDemo = false
    };

    private async Task LoadFoodsByIdAsync()
    {
        var foods = await QCFood.Data.QcDatabase.Instance.Connection.Table<FoodItem>().ToListAsync();
        _foodsById = foods.ToDictionary(f => f.Id);
    }
}
