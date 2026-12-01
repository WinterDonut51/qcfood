using System.Globalization;
using QCFood.Controls;
using QCFood.Models;
using QCFood.Services;
using QCFood.Resources.Styles;
using Microsoft.Maui.Layouts;

namespace QCFood.Pages;

// Log sheet: amount, raw or cooked, unit, submit and cancel.
public partial class LibraryPage
{
    private async Task OpenLogSheetAsync(FoodItem food, double? presetAmount, MealCategory? presetMeal = null)
    {
        _logFood = food;
        _logCooked = false;
        _logUsesMl = food.UsesMillilitres;

        var meal = presetMeal ?? InsertContext.Meal ?? _settings.MealFor(DateTime.Now);
        _logMeal = meal;

        LogName.Text = food.DisplayName;
        LogMeta.Text = $"{food.EnergyKj:0} kJ per 100 {food.UnitLabel} · " +
                       $"{food.ProteinGrams:0.#} g protein per 100 {food.UnitLabel}";

        var amount = presetAmount ?? await _log.GetMostCommonServingAsync(food);

        LogAmountEntry.Text = amount.ToString("0.##");
        LogQtyEntry.Text = "1";

        LogTargetLine.Text = $"Adding to {meal}";
        LogMealToggle.SelectedIndex = meal switch
        {
            MealCategory.Breakfast => 0,
            MealCategory.Lunch => 1,
            _ => 2
        };

        LogCookedGroup.IsVisible = food.CookedFactor > 1.001;

        PaintUnitChips();
        ApplyLogSegmentState();

        LogAmend();

        LogOverlay.IsVisible = true;
        await SheetOverlay.ShowAsync(LogOverlay, LogPanel, 700);
    }

    private void LogAmend()
    {
        LogAmountLabel.Text = _logUsesMl ? "Amount (ml)" : "Amount (g)";
        RecalcLog();
    }

    private async Task CloseLogSheetAsync()
    {
        await SheetOverlay.HideAsync(LogOverlay, LogPanel, 700);
        _logFood = null;
        _copyRequest = null;
    }

    private void OnUnitGramTapped(object sender, TappedEventArgs e)
    {
        _logUsesMl = false;
        PaintUnitChips();
        LogAmend();
    }

    private void OnUnitMlTapped(object sender, TappedEventArgs e)
    {
        _logUsesMl = true;
        PaintUnitChips();
        LogAmend();
    }

    private void PaintUnitChips()
    {
        UnitGSeg.BackgroundColor = _logUsesMl ? Color.FromArgb("#FFFFFF") : QcPalette.Accent;
        UnitGSeg.Stroke = _logUsesMl ? Color.FromArgb("#E2E8F0") : QcPalette.Accent;
        UnitGLabel.TextColor = _logUsesMl ? Color.FromArgb("#15202B") : Colors.White;

        UnitMlSeg.BackgroundColor = _logUsesMl ? QcPalette.Accent : Color.FromArgb("#FFFFFF");
        UnitMlSeg.Stroke = _logUsesMl ? QcPalette.Accent : Color.FromArgb("#E2E8F0");
        UnitMlLabel.TextColor = _logUsesMl ? Colors.White : Color.FromArgb("#15202B");
    }

    private void OnLogRawTapped(object sender, TappedEventArgs e)
    {
        _logCooked = false;
        ApplyLogSegmentState();
        RecalcLog();
    }

    private void OnLogCookedTapped(object sender, TappedEventArgs e)
    {
        _logCooked = true;
        ApplyLogSegmentState();
        RecalcLog();
    }

    private void ApplyLogSegmentState()
    {
        LogCookedToggle.SelectedIndex = _logCooked ? 1 : 0;
    }

    private void OnLogAmountChanged(object sender, TextChangedEventArgs e) => RecalcLog();

    private static double ParseNumber(string? text)
    {
        var clean = text?.Trim().Replace(',', '.') ?? string.Empty;

        if (!double.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out var value))
            return 0;

        return value < 0 ? 0 : value;
    }

    private double LogTotalAmount() =>
        ParseNumber(LogAmountEntry.Text) * Math.Max(ParseNumber(LogQtyEntry.Text), 0.01);

    private void RecalcLog()
    {
        if (_logFood is null) return;

        var totals = _logFood.NutritionFor(LogTotalAmount(), _logCooked);

        LogKjValue.Text = $"{totals.Kj:N0} kJ";
        LogProteinValue.Text = $"{totals.Protein:0.#} g";
        LogFatValue.Text = $"{totals.Fat:0.#} g";
        LogCarbsValue.Text = $"{totals.Carbs:0.#} g";
    }

    private async void OnLogSubmitClicked(object sender, EventArgs e)
    {
        if (_logFood is null) return;

        var total = LogTotalAmount();

        if (total <= 0)
        {
            await DisplayAlertAsync("Check the amount", "Enter an amount above zero.", "OK");
            return;
        }

        try
        {
            var meal = _logMeal;
            var servings = Math.Max(ParseNumber(LogQtyEntry.Text), 0.01);
            var wasAdding = InsertContext.Meal is not null || CopyRequest.Pending is not null;

            _logFood.UsesMillilitres = _logUsesMl;

            var copy = _copyRequest;

            var entry = await _log.LogFoodAsync(_logFood, total, servings, _logCooked, meal, InsertContext.Date);

            var name = _logFood.DisplayName;

            await CloseLogSheetAsync();

            _allFoods = await _library.GetAllFoodsAsync();
            _servingMap = await _log.GetMostCommonServingMapAsync();
            Rebuild();

            if (copy is not null)
            {
                _copyRequest = null;
                DateContext.Set(copy.ReturnTo);
                InsertContext.SetToast($"Added to {meal} · {name} · {entry.CalculatedKj:N0} kJ");
                await Shell.Current.GoToAsync("//entry");
                return;
            }

            if (wasAdding)
            {
                ReturnToEntry(meal, $"{name} · {entry.CalculatedKj:N0} kJ");
                return;
            }

            ShowToast($"Logged {name} · {entry.CalculatedKj:N0} kJ");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Could not log", ex.Message, "OK");
        }
    }

    // ===================== Nutrition table =====================

    /// <summary>
    /// Only the four graphed metrics are editable here. Saturated fat, sugars, fibre and
    /// sodium stay in the record but are left untouched on save.
    /// </summary>
    private static readonly (string Key, string Label, Func<FoodItem, double> Get, Action<FoodItem, double> Set)[] Metrics =
    {
        ("kj",      "Energy (kJ)",      f => f.EnergyKj,        (f, v) => f.EnergyKj = v),
        ("protein", "Protein (g)",      f => f.ProteinGrams,    (f, v) => f.ProteinGrams = v),
        ("fat",     "Fat - total (g)",  f => f.FatTotalGrams,   (f, v) => f.FatTotalGrams = v),
        ("carbs",   "Carbohydrate (g)", f => f.CarbsTotalGrams, (f, v) => f.CarbsTotalGrams = v)
    };

    private void BuildNutritionTable()
    {
        NutritionTable.ColumnDefinitions.Clear();
        NutritionTable.RowDefinitions.Clear();
        NutritionTable.Children.Clear();
        _nutritionCells.Clear();

        NutritionTable.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1.5, GridUnitType.Star)));
        NutritionTable.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        NutritionTable.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));

        NutritionTable.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        var perServingHeader = new Label
        {
            Text = "Per serving",
            FontSize = 11,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#5C6B7A"),
            HorizontalTextAlignment = TextAlignment.Center
        };

        Grid.SetColumn(perServingHeader, 1);
        NutritionTable.Children.Add(perServingHeader);

        var per100Header = new Label
        {
            Text = "Per 100",
            FontSize = 11,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#5C6B7A"),
            HorizontalTextAlignment = TextAlignment.Center
        };

        Grid.SetColumn(per100Header, 2);
        NutritionTable.Children.Add(per100Header);

        var row = 1;

        foreach (var metric in Metrics)
        {
            NutritionTable.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            var label = new Label
            {
                Text = metric.Label,
                FontSize = 12,
                TextColor = Color.FromArgb("#15202B"),
                VerticalOptions = LayoutOptions.Center,
                Margin = new Thickness(0, 4, 6, 4)
            };

            Grid.SetRow(label, row);
            Grid.SetColumn(label, 0);
            NutritionTable.Children.Add(label);

            var perServing = new Entry
            {
                Keyboard = Keyboard.Numeric,
                FontSize = 13,
                HorizontalTextAlignment = TextAlignment.End,
                BackgroundColor = Colors.Transparent,
                TextColor = Color.FromArgb("#15202B"),
                HeightRequest = 34
            };

            Grid.SetRow(perServing, row);
            Grid.SetColumn(perServing, 1);
            NutritionTable.Children.Add(perServing);

            var per100 = new Entry
            {
                Keyboard = Keyboard.Numeric,
                FontSize = 13,
                HorizontalTextAlignment = TextAlignment.End,
                BackgroundColor = Colors.Transparent,
                TextColor = Color.FromArgb("#15202B"),
                HeightRequest = 34
            };

            Grid.SetRow(per100, row);
            Grid.SetColumn(per100, 2);
            NutritionTable.Children.Add(per100);

            if (row > 1)
            {
                var divider = new BoxView
                {
                    HeightRequest = 1,
                    Color = Color.FromArgb("#EDF1F5"),
                    VerticalOptions = LayoutOptions.Start
                };

                Grid.SetRow(divider, row);
                Grid.SetColumn(divider, 0);
                Grid.SetColumnSpan(divider, 3);
                NutritionTable.Children.Add(divider);
            }

            var key = metric.Key;

            perServing.TextChanged += (_, _) => OnNutritionEdited(key, fromPerServing: true);
            per100.TextChanged += (_, _) => OnNutritionEdited(key, fromPerServing: false);

            _nutritionCells.Add((key, perServing, per100));

            row++;
        }
    }

    private double CurrentServingSize()
    {
        var serving = ParseNumber(FormServing.Text);
        return serving > 0 ? serving : 100;
    }

    private void OnNutritionEdited(string key, bool fromPerServing)
    {
        if (_syncingNutrition) return;

        var cell = _nutritionCells.FirstOrDefault(c => c.Key == key);
        if (cell.Per100 is null) return;

        var factor = CurrentServingSize() / 100.0;

        _syncingNutrition = true;

        try
        {
            if (fromPerServing)
            {
                var perServing = ParseNumber(cell.PerServing.Text);
                cell.Per100.Text = factor <= 0 ? string.Empty : (perServing / factor).ToString("0.##");
            }
            else
            {
                var per100 = ParseNumber(cell.Per100.Text);
                cell.PerServing.Text = (per100 * factor).ToString("0.##");
            }
        }
        finally
        {
            _syncingNutrition = false;
        }
    }

    private void OnServingSizeChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncingNutrition) return;

        _syncingNutrition = true;

        try
        {
            var factor = CurrentServingSize() / 100.0;

            foreach (var cell in _nutritionCells)
            {
                var per100 = ParseNumber(cell.Per100.Text);
                cell.PerServing.Text = (per100 * factor).ToString("0.##");
            }
        }
        finally
        {
            _syncingNutrition = false;
        }
    }

    private void LoadNutritionTable(FoodItem? food)
    {
        var factor = CurrentServingSize() / 100.0;

        _syncingNutrition = true;

        try
        {
            foreach (var (key, perServing, per100) in _nutritionCells)
            {
                var metric = Metrics.First(m => m.Key == key);

                if (food is null)
                {
                    per100.Text = string.Empty;
                    perServing.Text = string.Empty;
                    continue;
                }

                var value = metric.Get(food);

                per100.Text = value.ToString("0.##");
                perServing.Text = (value * factor).ToString("0.##");
            }
        }
        finally
        {
            _syncingNutrition = false;
        }
    }

    // ===================== Ingredient form =====================
}
