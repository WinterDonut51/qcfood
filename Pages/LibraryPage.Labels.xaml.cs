using QCFood.Controls;
using QCFood.Models;
using QCFood.Services;
using QCFood.Resources.Styles;

namespace QCFood.Pages;

// Label manager: list, add, rename and delete labels.
public partial class LibraryPage
{
    private void OpenLabelManager()
    {
        NewLabelEntry.Text = string.Empty;
        BuildLabelRows();

        LabelOverlay.IsVisible = true;
        _ = SheetOverlay.ShowAsync(LabelOverlay, LabelPanel, 620);
    }

    private async Task CloseLabelManagerAsync()
    {
        await SheetOverlay.HideAsync(LabelOverlay, LabelPanel, 620);

        _categories = await _library.GetCategoriesAsync();
        BuildFilters();
        RenderChips();

        if (FormOverlay.IsVisible) RenderFormChips();

        Rebuild();
    }

    private void BuildLabelRows()
    {
        LabelRows.Children.Clear();

        foreach (var category in _categories)
        {
            var count = _usage.TryGetValue(category.Id, out var n) ? n : 0;

            var nameLabel = new Label
            {
                Text = category.Name,
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#1C1C1E")
            };

            var countLabel = new Label
            {
                Text = category.IsSystem
                    ? $"System fallback · {count} ingredient{(count == 1 ? "" : "s")}"
                    : $"{count} ingredient{(count == 1 ? "" : "s")}",
                FontSize = 11,
                TextColor = Color.FromArgb("#737373")
            };

            var textStack = new VerticalStackLayout { Spacing = 1 };
            textStack.Children.Add(nameLabel);
            textStack.Children.Add(countLabel);

            var rowGrid = new Grid { ColumnSpacing = 6 };
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

            rowGrid.Children.Add(textStack);

            var id = category.Id;

            {
                var pencil = new Border
                {
                    AutomationId = category.IsSystem ? "L5.bag.edit" : "L5.edit",
                    WidthRequest = 34,
                    HeightRequest = 34,
                    BackgroundColor = Color.FromArgb("#F0EBFF"),
                    StrokeThickness = 0,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 17 },
                    Padding = 0,
                    VerticalOptions = LayoutOptions.Center,
                    Content = new Image
                    {
                        Source = "pencil.png",
                        WidthRequest = 18,
                        HeightRequest = 18,
                        HorizontalOptions = LayoutOptions.Center,
                        VerticalOptions = LayoutOptions.Center
                    }
                };

                var pencilTap = new TapGestureRecognizer();
                pencilTap.Tapped += async (_, _) => await RenameLabelAsync(id);
                pencil.GestureRecognizers.Add(pencilTap);

                Grid.SetColumn(pencil, 1);
                rowGrid.Children.Add(pencil);

                if (!category.IsSystem)
                {
                    var cross = new Border
                    {
                        AutomationId = "L5.del",
                        WidthRequest = 34,
                        HeightRequest = 34,
                        BackgroundColor = Color.FromArgb("#FBE4E4"),
                        StrokeThickness = 0,
                        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 17 },
                        Padding = 0,
                        VerticalOptions = LayoutOptions.Center,
                        Content = new Label
                        {
                            Text = "\u00D7",
                            FontSize = 20,
                            FontAttributes = FontAttributes.Bold,
                            TextColor = Color.FromArgb("#E5484D"),
                            HorizontalOptions = LayoutOptions.Center,
                            VerticalOptions = LayoutOptions.Center
                        }
                    };

                    var crossTap = new TapGestureRecognizer();
                    crossTap.Tapped += async (_, _) => await DeleteLabelAsync(id);
                    cross.GestureRecognizers.Add(crossTap);

                    Grid.SetColumn(cross, 2);
                    rowGrid.Children.Add(cross);
                }
            }
            var row = new Border
            {
                StrokeThickness = 1,
                Stroke = Color.FromArgb("#E6E6E6"),
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                Padding = new Thickness(11, 8),
                Content = rowGrid
            };

            LabelRows.Children.Add(row);
        }
    }

    private void OnAddLabelTapped(object sender, TappedEventArgs e) => OnAddLabelClicked(sender, EventArgs.Empty);
    private async void OnAddLabelClicked(object sender, EventArgs e)
    {
        var name = NewLabelEntry.Text?.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlertAsync("Name required", "Type a label name first.", "OK");
            return;
        }

        if (!await _library.LabelNameIsFreeAsync(name, 0))
        {
            await DisplayAlertAsync("Already exists", $"\"{name}\" is already a label.", "OK");
            return;
        }

        try
        {
            await _library.SaveCategoryAsync(new Category
            {
                Name = name,
                SortOrder = _categories.Count,
                ColourHex = "#6D4AFF"
            });

            NewLabelEntry.Text = string.Empty;

            _categories = await _library.GetCategoriesAsync();
            _usage = await _library.GetCategoryUsageAsync();

            BuildFilters();
            RenderChips();
            BuildLabelRows();

            if (FormOverlay.IsVisible) RenderFormChips();

            Rebuild();

            ShowToast($"Added label {name}");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Could not add", ex.Message, "OK");
        }
    }

    private async Task RenameLabelAsync(int categoryId)
    {
        var category = _categories.FirstOrDefault(c => c.Id == categoryId);
        if (category is null) return;

        var name = await DisplayPromptAsync("Rename label", "New name:",
            initialValue: category.Name, maxLength: 40);

        if (string.IsNullOrWhiteSpace(name)) return;

        name = name.Trim();

        if (!await _library.LabelNameIsFreeAsync(name, categoryId))
        {
            await DisplayAlertAsync("Already exists", $"\"{name}\" is already a label.", "OK");
            return;
        }

        try
        {
            category.Name = name;
            await _library.SaveCategoryAsync(category);

            _categories = await _library.GetCategoriesAsync();

            BuildFilters();
            RenderChips();
            BuildLabelRows();

            if (FormOverlay.IsVisible) RenderFormChips();

            Rebuild();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Could not rename", ex.Message, "OK");
        }
    }

    private async Task DeleteLabelAsync(int categoryId)
    {
        var category = _categories.FirstOrDefault(c => c.Id == categoryId);
        if (category is null) return;

        if (category.IsSystem)
        {
            await DisplayAlertAsync("Bag is protected",
                "The Bag label is the required fallback and cannot be deleted.", "OK");
            return;
        }

        var count = _usage.TryGetValue(categoryId, out var n) ? n : 0;

        var confirmed = await DisplayAlertAsync(
            "Delete label?",
            count == 0
                ? $"Remove \"{category.Name}\". Nothing uses it."
                : $"Remove \"{category.Name}\". {count} ingredient(s) will fall back to Bag.",
            "Delete", "Cancel");

        if (!confirmed) return;

        try
        {
            await _library.DeleteCategoryAsync(category);

            _categories = await _library.GetCategoriesAsync();
            _usage = await _library.GetCategoryUsageAsync();
            _allFoods = await _library.GetAllFoodsAsync();
            _maps = await _library.GetAllCategoryMapsAsync();

            _selectedLabels.Remove(categoryId);

            BuildFilters();
            RenderChips();
            BuildLabelRows();

            if (FormOverlay.IsVisible) RenderFormChips();

            Rebuild();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Could not delete", ex.Message, "OK");
        }
    }

    /// <summary>Closes the add-ingredient sheet without logging anything.</summary>
    private void OnLogCancelClicked(object sender, EventArgs e)
    {
        _ = SheetOverlay.HideAsync(LogOverlay, LogPanel, 700);
    }
}
