using System.Globalization;
using QCFood.Controls;
using QCFood.Models;
using QCFood.Services;
using QCFood.ViewModels;
using QCFood.Resources.Styles;
using Microsoft.Maui.Layouts;

namespace QCFood.Pages;

// Ingredient form: metric fields, nutrition table, save and delete.
public partial class LibraryPage
{
    private void OpenForm(FoodItem? food)
    {
        _formFood = food;
        _formUsesMl = food?.UsesMillilitres ?? false;

        FormTitle.Text = food is null ? "New ingredient" : "Edit ingredient";
        FormDeleteButton.IsVisible = food is not null;

        FormName.Text = food?.Name ?? string.Empty;
        FormBrand.Text = food?.Brand ?? string.Empty;
        FormServing.Text = food?.DefaultServingGrams.ToString("0.##") ?? "100";
        FormCookFactor.Text = food?.CookedFactor.ToString("0.##") ?? "1";

        _formIconId = food?.IconId ?? 0;
        PaintFormIcon();

        PaintFormUnitChips();
        LoadNutritionTable(food);
        _ = LoadFormLabelChipsAsync(food?.Id ?? 0);

        FormOverlay.IsVisible = true;
        _ = SheetOverlay.ShowAsync(FormOverlay, FormPanel, 720);
    }

    private async Task CloseFormAsync()
    {
        await SheetOverlay.HideAsync(FormOverlay, FormPanel, 720);
        _formFood = null;
    }

    private async void OnEditFoodClicked(object sender, EventArgs e)
    {
        var food = _logFood;
        if (food is null) return;

        await CloseLogSheetAsync();
        OpenForm(food);
    }

    private void OnFormUnitGramTapped(object sender, TappedEventArgs e)
    {
        _formUsesMl = false;
        PaintFormUnitChips();
    }

    private void OnFormUnitMlTapped(object sender, TappedEventArgs e)
    {
        _formUsesMl = true;
        PaintFormUnitChips();
    }

    private void PaintFormUnitChips()
    {
        FormUnitGSeg.BackgroundColor = _formUsesMl ? Color.FromArgb("#FFFFFF") : QcPalette.Accent;
        FormUnitGSeg.Stroke = _formUsesMl ? Color.FromArgb("#E6E6E6") : QcPalette.Accent;
        FormUnitGLabel.TextColor = _formUsesMl ? Color.FromArgb("#1C1C1E") : Colors.White;

        FormUnitMlSeg.BackgroundColor = _formUsesMl ? QcPalette.Accent : Color.FromArgb("#FFFFFF");
        FormUnitMlSeg.Stroke = _formUsesMl ? QcPalette.Accent : Color.FromArgb("#E6E6E6");
        FormUnitMlLabel.TextColor = _formUsesMl ? Colors.White : Color.FromArgb("#1C1C1E");
    }

    private async Task LoadFormLabelChipsAsync(int foodItemId)
    {
        var existing = foodItemId > 0
            ? await _library.GetCategoryIdsForFoodAsync(foodItemId)
            : new List<int>();

        _formLabels.Clear();
        foreach (var id in existing)
            _formLabels.Add(id);

        RenderFormChips();
    }

    private void RenderFormChips()
    {
        FormLabelChipHost.Children.Clear();

        foreach (var category in _categories)
        {
            var border = MakeFormChip(category);

            FlexLayout.SetGrow(border, 0);
            FlexLayout.SetShrink(border, 0);
            FlexLayout.SetBasis(border, FlexBasis.Auto);

            FormLabelChipHost.Children.Add(border);
        }

        // Pencil chip last: a shortcut into the label manager without leaving the form.
        var pencil = new Border
            {
                AutomationId = "L4.lab.edit",
                WidthRequest = 30,
                HeightRequest = 30,
                StrokeThickness = 1,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 15 },
                Padding = new Thickness(0),
                Margin = new Thickness(0, 0, 4, 4),
                BackgroundColor = Color.FromArgb("#F0EBFF"),
                Stroke = QcPalette.Accent,
                Content = new Image
                {
                    Source = "pencil.png",
                    WidthRequest = 18,
                    HeightRequest = 18,
                    Aspect = Aspect.AspectFit,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                }
            };

        FlexLayout.SetGrow(pencil, 0);
        FlexLayout.SetShrink(pencil, 0);
        FlexLayout.SetBasis(pencil, FlexBasis.Auto);

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await OpenLabelManagerFromFormAsync();
        pencil.GestureRecognizers.Add(tap);

        FormLabelChipHost.Children.Add(pencil);
    }

    private async Task OpenLabelManagerFromFormAsync()
    {
        OpenLabelManager();
        await Task.CompletedTask;
    }

    private View MakeFormChip(Category category)
    {
        var selected = _formLabels.Contains(category.Id);

        var border = new Border
        {
            AutomationId = "L4.lab.chip",
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 15 },
            Padding = new Thickness(11, 6),
            Margin = new Thickness(0, 0, 4, 4),
            BackgroundColor = selected ? QcPalette.Accent : Color.FromArgb("#FFFFFF"),
            Stroke = selected ? QcPalette.Accent : Color.FromArgb("#E6E6E6"),
            Content = new Label
            {
                Text = category.Name,
                FontSize = 12,
                TextColor = selected ? Colors.White : Color.FromArgb("#1C1C1E")
            }
        };

        var id = category.Id;
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            if (!_formLabels.Add(id))
                _formLabels.Remove(id);

            RenderFormChips();
        };

        border.GestureRecognizers.Add(tap);
        return border;
    }

    private async void OnFormSaveClicked(object sender, EventArgs e)
    {
        var name = FormName.Text?.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlertAsync("Name required", "Give the ingredient a name.", "OK");
            return;
        }

        try
        {
            var isNew = _formFood is null;
            var food = _formFood ?? new FoodItem();

            food.Name = name;
            food.Brand = FormBrand.Text?.Trim() ?? string.Empty;
            food.IconId = _formIconId;   // 0 keeps the automatic guess

            // Only the four visible metrics are written. Saturated fat, sugars, fibre
            // and sodium keep whatever they already held.
            foreach (var (key, _, per100) in _nutritionCells)
            {
                var metric = Metrics.First(m => m.Key == key);
                metric.Set(food, ParseNumber(per100.Text));
            }

            var serving = ParseNumber(FormServing.Text);
            if (serving <= 0) serving = 100;

            food.DefaultServingGrams = serving;
            if (isNew) food.LastConsumedGrams = serving;
            food.UsesMillilitres = _formUsesMl;

            var factor = ParseNumber(FormCookFactor.Text);
            food.CookedFactor = factor <= 0 ? 1.0 : factor;

            await _library.SaveFoodAsync(food);
            await _library.SetCategoriesForFoodAsync(food.Id, _formLabels);

            await CloseFormAsync();
            await ReloadAsync();

            ShowToast(isNew ? $"Added {food.Name}" : $"Updated {food.Name}");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Could not save", ex.Message, "OK");
        }
    }

    private async void OnFormDeleteClicked(object sender, EventArgs e)
    {
        if (_formFood is null) return;

        var name = _formFood.Name;

        var confirmed = await DisplayAlertAsync(
            "Delete this ingredient?",
            $"Removes {name} from the library. Days already logged keep their record, shown as read-only.",
            "Delete", "Cancel");

        if (!confirmed) return;

        try
        {
            await _library.DeleteFoodAsync(_formFood);
            await CloseFormAsync();
            await ReloadAsync();

            ShowToast($"Deleted {name}");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Could not delete", ex.Message, "OK");
        }
    }

    // ===================== Location labels manager =====================
}
