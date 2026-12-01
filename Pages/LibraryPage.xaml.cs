using System.Collections.ObjectModel;
using System.Globalization;
using QCFood.Controls;
using QCFood.Data;
using QCFood.Models;
using QCFood.Services;
using Microsoft.Maui.Layouts;
using QCFood.ViewModels;

namespace QCFood.Pages;

public partial class LibraryPage : ContentPage, IQueryAttributable
{
    private const int ArchiveAfterDays = 30;

    private string? _pendingSheet;

    private readonly LibraryService _library = new();
    private readonly LogService _log = new();
    private readonly AppSettings _settings = AppSettings.Instance;

    private List<FoodItem> _allFoods = new();
    private List<FoodCategoryMap> _maps = new();
    private List<Category> _categories = new();
    private List<Recipe> _recipesCache = new();
    private Dictionary<int, int> _usage = new();
    private Dictionary<int, double> _servingMap = new();

    private readonly HashSet<int> _selectedLabels = new();
    private bool _bagSelected = true;
    private bool _allSelected = true;

    private CancellationTokenSource? _searchCts;
    private CancellationTokenSource? _toastCts;

    private FoodItem? _logFood;
    private bool _logCooked;
    private bool _logUsesMl;
    private MealCategory _logMeal = MealCategory.Breakfast;
    private CopyRequest.Request? _copyRequest;

    private FoodItem? _formFood;
    private bool _formUsesMl;

    private readonly HashSet<int> _formLabels = new();

    private Recipe? _openRecipe;
    private List<(FoodItem Food, double Grams)> _openIngredients = new();

    private readonly List<(string Key, Entry PerServing, Entry Per100)> _nutritionCells = new();
    private bool _syncingNutrition;

    public ObservableCollection<FilterChip> Filters { get; } = new();
    public ObservableCollection<LibraryGroup> SearchGroups { get; } = new();

    private bool _isFoodMode = true;
    public bool IsFoodMode
    {
        get => _isFoodMode;
        private set { _isFoodMode = value; OnPropertyChanged(); }
    }

    public LibraryPage()
    {
        InitializeComponent();
        BindingContext = this;
        FoodsToggle.SetLabels("Ingredients", "Recipes");
        FoodsToggle.SelectionChanged += (_, i) => SetMode(i == 0);
        LogCookedToggle.SelectionChanged += (_, i) => { _logCooked = i == 1; RecalcLog(); };
        LogCookedToggle.SetLabels("Raw", "Cooked");
        LogMealToggle.SetLabels("Breakfast", "Lunch", "Dinner");
        LogMealToggle.SelectionChanged += (_, i) =>
        {
            _logMeal = i switch { 0 => MealCategory.Breakfast, 1 => MealCategory.Lunch, _ => MealCategory.Dinner };
            LogTargetLine.Text = $"Adding to {_logMeal}";
        };

        BuildNutritionTable();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        PencilImage.Source = ImageSource.FromFile("pencil.png");

        try
        {
            await QcDatabase.Instance.InitializeAsync();

            if (InsertContext.Meal is not null) SetMode(foodMode: true);
        OverlaySweep();

            await ReloadAsync();

            await OpenPendingSheetAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Database error", ex.ToString(), "OK");
        }
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _pendingSheet = query.TryGetValue("sheet", out var value)
            ? Uri.UnescapeDataString(value?.ToString() ?? string.Empty)
            : null;
    }

    private async Task OpenPendingSheetAsync()
    {
        if (await OpenCopyRequestAsync()) return;

        var sheet = _pendingSheet;
        _pendingSheet = null;
        if (string.IsNullOrEmpty(sheet)) return;

        switch (sheet)
        {
            case "add":
                SetMode(foodMode: true);
                if (_allFoods.Count > 0) await OpenLogSheetAsync(_allFoods[0], null);
                break;

            case "form":
                SetMode(foodMode: true);
                OpenForm(_allFoods.Count > 0 ? _allFoods[0] : null);
                break;

            case "labels":
                OpenLabelManager();
                break;

            case "recipe":
                SetMode(foodMode: false);
                if (_recipesCache.Count > 0) await OpenRecipeAsync(_recipesCache[0].Id);
                break;
        }
    }

    /// <summary>
    /// Opens the add sheet pre-filled from an entry on a past day: same ingredient,
    /// amount, servings, unit, raw/cooked state and meal. The user adjusts and confirms,
    /// and the entry is logged to today.
    /// </summary>
    private async Task<bool> OpenCopyRequestAsync()
    {
        var request = CopyRequest.Take();
        if (request is null) return false;

        _copyRequest = request;

        var food = await _library.GetFoodAsync(request.FoodItemId);

        if (food is null)
        {
            await DisplayAlert("Cannot copy", "That ingredient is no longer in the library.", "OK");
            return false;
        }

        SetMode(foodMode: true);

        await OpenLogSheetAsync(food, request.Amount, request.Meal);

        _logUsesMl = request.MeasuredInMl;
        _logCooked = request.IsCooked;
        LogQtyEntry.Text = request.Quantity.ToString("0.##");

        PaintUnitChips();
        ApplyLogSegmentState();
        LogAmend();

        return true;
    }

    private void OverlaySweep()
    {
        SheetOverlay.HideNow(LabelOverlay, PageContent);
        SheetOverlay.HideNow(RecipeOverlay, PageContent);
        SheetOverlay.HideNow(FormOverlay, PageContent);
        SheetOverlay.HideNow(LogOverlay, PageContent);
        SheetOverlay.HideNow(SearchOverlay, PageContent);
    }
    protected override bool OnBackButtonPressed()
    {
        if (SearchOverlay.IsVisible) { CloseSearch(); return true; }
        if (LogOverlay.IsVisible) { _ = CloseLogSheetAsync(); return true; }
        if (FormOverlay.IsVisible) { _ = CloseFormAsync(); return true; }
        if (RecipeOverlay.IsVisible) { _ = CloseRecipeAsync(); return true; }
        if (LabelOverlay.IsVisible) { _ = CloseLabelManagerAsync(); return true; }

        InsertContext.Clear();
        _ = Shell.Current.GoToAsync("//entry");
        return true;
    }

    // ===================== Loading =====================

    private async Task ReloadAsync()
    {
        _categories = await _library.GetCategoriesAsync();
        _usage = await _library.GetCategoryUsageAsync();
        _allFoods = await _library.GetAllFoodsAsync();
        _maps = await _library.GetAllCategoryMapsAsync();
        _recipesCache = await _library.GetRecipesAsync();
        _servingMap = await _log.GetMostCommonServingMapAsync();

        BuildFilters();
        RenderChips();
        Rebuild();
    }

    // ===================== Mode =====================

    private void OnFoodsModeTapped(object sender, TappedEventArgs e) => SetMode(foodMode: true);

    private void OnRecipesModeTapped(object sender, TappedEventArgs e) => SetMode(foodMode: false);

    private void SetMode(bool foodMode)
    {
        IsFoodMode = foodMode;
        FoodsToggle.SelectedIndex = foodMode ? 0 : 1;
        RenderChips();
        Rebuild();
    }

    // ===================== Chips =====================

    private void RenderChips()
    {
        FilterChipHost.Children.Clear();
        FilterChipHost.IsVisible = IsFoodMode;

        if (!IsFoodMode) return;

        foreach (var chip in Filters)
        {
            var border = MakeChip(chip);

            FlexLayout.SetGrow(border, 0);
            FlexLayout.SetShrink(border, 0);
            FlexLayout.SetBasis(border, FlexBasis.Auto);

            FilterChipHost.Children.Add(border);
        }
    }

    private View MakeChip(FilterChip chip)
    {
        var border = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 15 },
            Padding = new Thickness(12, 5),
            Margin = new Thickness(0, 0, 3, 3),
            BackgroundColor = chip.BackgroundColor,
            Stroke = chip.StrokeColor,
            Content = new Label
            {
                Text = (chip.Name.Length > 8 ? chip.Name.Substring(0, 8) + "\u2026" : chip.Name),
                FontSize = 12,
                TextColor = chip.TextColor,
                    LineBreakMode = LineBreakMode.NoWrap,
                    MaxLines = 1
            }
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => OnFilterChipActivated(chip);
        border.GestureRecognizers.Add(tap);

        return border;
    }

    private void OnFilterChipActivated(FilterChip chip)
    {
        if (_allSelected)
        {
            _allSelected = false;
            _selectedLabels.Clear();
            _bagSelected = false;

            if (chip.IsBag)
                _bagSelected = true;
            else if (chip.CategoryId is int only)
                _selectedLabels.Add(only);
        }
        else
        {
            if (chip.IsBag)
                _bagSelected = !_bagSelected;
            else if (chip.CategoryId is int id)
            {
                if (!_selectedLabels.Add(id)) _selectedLabels.Remove(id);
            }

            if (_selectedLabels.Count == 0 && !_bagSelected)
                _allSelected = true;
        }

        RefreshChipSelection();
        RenderChips();
        Rebuild();
    }

    private void RefreshChipSelection()
    {
        foreach (var chip in Filters)
        {
            chip.IsSelected = _allSelected
                || (chip.IsBag ? _bagSelected
                               : chip.CategoryId is int id && _selectedLabels.Contains(id));
        }
    }

    private void BuildFilters()
    {
        Filters.Clear();

        var ordered = _categories
            .Select(FilterChip.FromModel)
            .OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        foreach (var chip in ordered)
            Filters.Add(chip);

        RefreshChipSelection();
    }

    private void OnOpenLabels(object sender, TappedEventArgs e) => OpenLabelManager();

    // ===================== Search =====================

    private void OnOpenSearch(object sender, TappedEventArgs e)
    {
        QuickSearch.Text = string.Empty;
        SearchGroups.Clear();

        SearchOverlay.Opacity = 0;
        SearchOverlay.IsVisible = true;
        _ = SearchOverlay.FadeToAsync(1, 170, Easing.CubicOut);

        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(150), () => QuickSearch.Focus());
    }

    private void CloseSearch()
    {
        SearchOverlay.IsVisible = false;
        SearchOverlay.Opacity = 1;
        QuickSearch.Unfocus();
    }

    private void OnQuickSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        _searchCts?.Cancel();
        _searchCts?.Dispose();
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;

        _ = DebouncedSearchAsync(token);
    }

    private async Task DebouncedSearchAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(180, token);
            if (token.IsCancellationRequested) return;

            BuildSearchResults();
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async void OnSearchResultTapped(object sender, TappedEventArgs e)
    {
        if (sender is not BindableObject { BindingContext: LibraryTile tile }) return;

        CloseSearch();

        if (tile.IsRecipe && tile.RecipeId > 0)
        {
            await OpenRecipeAsync(tile.RecipeId);
            return;
        }

        if (tile.FoodId <= 0) return;

        await OpenFoodByIdAsync(tile.FoodId);
    }

    // ===================== Rebuild =====================

    private void Rebuild()
    {
        if (IsFoodMode) BuildBrowse();
        else _ = BuildRecipeListAsync();
    }

    private double ServingFor(FoodItem food) =>
        _servingMap.TryGetValue(food.Id, out var amount) && amount > 0
            ? amount
            : food.LastConsumedGrams;

    private IEnumerable<FoodItem> CurrentFoodQuery()
    {
        if (_allSelected) return _allFoods;

        var allowed = new HashSet<int>();

        if (_selectedLabels.Count > 0)
        {
            foreach (var map in _maps.Where(m => _selectedLabels.Contains(m.CategoryId)))
                allowed.Add(map.FoodItemId);
        }

        if (_bagSelected)
        {
            var labelled = _maps.Select(m => m.FoodItemId).ToHashSet();

            foreach (var food in _allFoods.Where(f => !labelled.Contains(f.Id)))
                allowed.Add(food.Id);
        }

        return _allFoods.Where(f => allowed.Contains(f.Id));
    }

    private List<FoodItem> FreshFoods() =>
        CurrentFoodQuery()
            .Where(f => f.LastUsedUtc > DateTime.UtcNow.AddDays(-ArchiveAfterDays))
            .OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(f => f.Id)
            .ToList();

    private List<FoodItem> StaleFoods() =>
        CurrentFoodQuery()
            .Where(f => f.LastUsedUtc <= DateTime.UtcNow.AddDays(-ArchiveAfterDays))
            .OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(f => f.Id)
            .ToList();

    private void BuildBrowse()
    {
        var fresh = FreshFoods();
        var stale = StaleFoods();

        BuildIngredientRows(IngredientRows, fresh, archived: false);
        BuildIngredientRows(ArchiveRows, stale, archived: true);

        IngredientCard.IsVisible = fresh.Count > 0;
        ArchiveCard.IsVisible = stale.Count > 0;
        RecipeCard.IsVisible = false;

        EmptyLabel.IsVisible = fresh.Count == 0 && stale.Count == 0;
    }

    private void BuildIngredientRows(
        VerticalStackLayout host, IEnumerable<FoodItem> foods, bool archived)
    {
        host.Children.Clear();

        foreach (var food in foods)
        {
            var serving = ServingFor(food);
            var kj = food.NutritionFor(serving, false).Kj;

            var subtitle = string.IsNullOrWhiteSpace(food.Brand)
                ? $"{serving:0} {food.UnitLabel}"
                : $"{food.Brand} · {serving:0} {food.UnitLabel}";

            var name = new Label
            {
                Text = food.Name,
                FontSize = 14,
                TextColor = Color.FromArgb("#15202B"),
                LineBreakMode = LineBreakMode.TailTruncation
            };

            var sub = new Label
            {
                Text = subtitle,
                FontSize = 12,
                TextColor = Color.FromArgb("#5C6B7A"),
                LineBreakMode = LineBreakMode.TailTruncation
            };

            var stack = new VerticalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center };
            stack.Children.Add(name);
            stack.Children.Add(sub);

            var energy = new Label
            {
                Text = $"{kj:N0} kJ",
                FontSize = 14,
                TextColor = Color.FromArgb("#15202B"),
                VerticalOptions = LayoutOptions.Center
            };

            var row = new Grid { ColumnSpacing = 8 };
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

            row.Children.Add(stack);
            Grid.SetColumn(energy, 1);
            row.Children.Add(energy);

            var wrapper = new Border
            {
                Padding = new Thickness(0, 5),
                BackgroundColor = Colors.Transparent,
                StrokeThickness = 0,
                Content = row,
                Opacity = archived ? 0.5 : 1.0
            };

            var id = food.Id;
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await OpenFoodByIdAsync(id);
            wrapper.GestureRecognizers.Add(tap);

            host.Children.Add(wrapper);
        }
    }

    private async Task OpenFoodByIdAsync(int foodId)
    {
        var food = await _library.GetFoodAsync(foodId);
        if (food is null) return;

        await OpenLogSheetAsync(food, null);
    }

    private async Task BuildRecipeListAsync()
    {
        var recipes = await _library.GetRecipesAsync();

        _recipesCache = recipes;

        RecipeRows.Children.Clear();

        foreach (var recipe in recipes)
        {
            var name = new Label
            {
                Text = recipe.Name,
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#15202B"),
                LineBreakMode = LineBreakMode.TailTruncation
            };

            var sub = new Label
            {
                Text = string.IsNullOrWhiteSpace(recipe.Description)
                    ? "No method recorded yet"
                    : recipe.Description,
                FontSize = 12,
                TextColor = Color.FromArgb("#5C6B7A"),
                MaxLines = 2,
                LineBreakMode = LineBreakMode.TailTruncation
            };

            var stack = new VerticalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center };
            stack.Children.Add(name);
            stack.Children.Add(sub);

            var chevron = new Label
            {
                Text = "\u203A",
                FontSize = 18,
                TextColor = Color.FromArgb("#5C6B7A"),
                VerticalOptions = LayoutOptions.Center
            };

            var row = new Grid { ColumnSpacing = 8 };
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

            row.Children.Add(stack);
            Grid.SetColumn(chevron, 1);
            row.Children.Add(chevron);

            var wrapper = new Border
            {
                Padding = new Thickness(0, 6),
                BackgroundColor = Colors.Transparent,
                StrokeThickness = 0,
                Content = row
            };

            var id = recipe.Id;
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await OpenRecipeAsync(id);
            wrapper.GestureRecognizers.Add(tap);

            RecipeRows.Children.Add(wrapper);
        }

        IngredientCard.IsVisible = false;
        ArchiveCard.IsVisible = false;
        RecipeCard.IsVisible = recipes.Count > 0;

        EmptyLabel.IsVisible = recipes.Count == 0;
    }

    private void BuildSearchResults()
    {
        var term = QuickSearch.Text?.Trim();

        SearchGroups.Clear();

        if (string.IsNullOrWhiteSpace(term)) return;

        var recipes = _recipesCache
            .Where(r => r.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        r.Description.Contains(term, StringComparison.OrdinalIgnoreCase))
            .OrderBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var foods = _allFoods
            .Where(f => f.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        f.Brand.Contains(term, StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        if (recipes.Count > 0)
            SearchGroups.Add(new LibraryGroup(
                "Recipes",
                $"{recipes.Count} match{(recipes.Count == 1 ? "" : "es")}",
                recipes.Select(LibraryTile.FromRecipe)));

        if (foods.Count > 0)
            SearchGroups.Add(new LibraryGroup(
                "Ingredients",
                $"{foods.Count} match{(foods.Count == 1 ? "" : "es")}",
                foods.Select(f => LibraryTile.FromFood(f, false, ServingFor(f)))));
    }

    // ===================== Rows =====================

    private void OnNewFoodTapped(object sender, TappedEventArgs e)
    {
        if (IsFoodMode) OpenForm(null);
        else _ = Shell.Current.GoToAsync("recipe-editor");
    }

    // ===================== Recipe detail =====================

    private async Task OpenRecipeAsync(int recipeId)
    {
        var recipe = await _library.GetRecipeAsync(recipeId);
        if (recipe is null) return;

        _openRecipe = recipe;
        _openIngredients = await _library.GetIngredientFoodsAsync(recipeId);

        RecipeTitle.Text = recipe.Name;

        RecipeInitial.Text = string.IsNullOrWhiteSpace(recipe.Name)
            ? "?"
            : recipe.Name[..1].ToUpperInvariant();

        var totals = _openIngredients.Aggregate(
            NutritionTotals.Zero,
            (sum, line) => sum + line.Food.NutritionFor(line.Grams, false));

        RecipeSubtitle.Text = _openIngredients.Count == 0
            ? "No ingredients linked"
            : $"{_openIngredients.Count} ingredient{(_openIngredients.Count == 1 ? "" : "s")} · " +
              $"{totals.Kj:N0} kJ · {totals.Protein:N0} g protein";

        RecipeDescription.Text = string.IsNullOrWhiteSpace(recipe.Description)
            ? "No method recorded yet."
            : recipe.Description;

        BuildIngredientTiles();

        RecipeTotals.Text = _openIngredients.Count == 0
            ? "The source ingredients may have been deleted."
            : "Tap an ingredient to log it individually, or log the whole recipe below. Tap the name to edit.";

        var editTap = new TapGestureRecognizer();
        editTap.Tapped += async (_, _) =>
        {
            var id = recipe.Id;
            await CloseRecipeAsync();
            await Shell.Current.GoToAsync($"recipe-editor?recipeId={id}");
        };

        RecipeTitle.GestureRecognizers.Clear();
        RecipeTitle.GestureRecognizers.Add(editTap);

        RecipeOverlay.IsVisible = true;
        await SheetOverlay.ShowAsync(RecipeOverlay, PageContent, RecipePanel, 700);
    }

    private void BuildIngredientTiles()
    {
        RecipeIngredientTiles.Children.Clear();

        foreach (var (food, grams) in _openIngredients)
        {
            var initial = string.IsNullOrWhiteSpace(food.Name) ? "?" : food.Name[..1].ToUpperInvariant();

            var stack = new VerticalStackLayout { Spacing = 2 };

            stack.Children.Add(new Border
            {
                BackgroundColor = Color.FromArgb("#E7F1FB"),
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
                HeightRequest = 40,
                Content = new Label
                {
                    Text = initial,
                    FontSize = 16,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#0072CE"),
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                }
            });

            stack.Children.Add(new Label
            {
                Text = food.Name,
                FontSize = 9,
                MaxLines = 2,
                LineBreakMode = LineBreakMode.TailTruncation,
                HorizontalTextAlignment = TextAlignment.Center
            });

            stack.Children.Add(new Label
            {
                Text = $"{grams:0} {food.UnitLabel}",
                FontSize = 8,
                TextColor = Color.FromArgb("#5C6B7A"),
                HorizontalTextAlignment = TextAlignment.Center
            });

            var tile = new Border
            {
                BackgroundColor = Color.FromArgb("#FFFFFF"),
                Stroke = Color.FromArgb("#E2E8F0"),
                StrokeThickness = 1,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                Padding = new Thickness(5),
                WidthRequest = 76,
                Margin = new Thickness(0, 0, 6, 6),
                Content = stack
            };

            var capturedFood = food;
            var capturedGrams = grams;

            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) =>
            {
                await CloseRecipeAsync();
                await OpenLogSheetAsync(capturedFood, capturedGrams);
            };

            tile.GestureRecognizers.Add(tap);
            RecipeIngredientTiles.Children.Add(tile);
        }
    }

    private async Task CloseRecipeAsync()
    {
        await SheetOverlay.HideAsync(RecipeOverlay, PageContent, RecipePanel, 700);
        _openRecipe = null;
        _openIngredients.Clear();
    }

    private async void OnLogRecipeClicked(object sender, EventArgs e)
    {
        if (_openRecipe is null || _openIngredients.Count == 0)
        {
            await DisplayAlert("Nothing to add", "This recipe has no linked ingredients.", "OK");
            return;
        }

        try
        {
            var meal = InsertContext.Meal ?? _settings.MealFor(DateTime.Now);
            var when = InsertContext.Date;
            var name = _openRecipe.Name;
            var total = NutritionTotals.Zero;

            foreach (var (food, grams) in _openIngredients)
            {
                var entry = await _log.LogFoodAsync(food, grams, 1, false, meal, when);
                total += new NutritionTotals(
                    entry.CalculatedKj, entry.CalculatedProtein, entry.CalculatedFat, entry.CalculatedCarbs);
            }

            var wasAdding = InsertContext.Meal is not null;

            await CloseRecipeAsync();
            _allFoods = await _library.GetAllFoodsAsync();
            _servingMap = await _log.GetMostCommonServingMapAsync();
            Rebuild();

            if (wasAdding)
            {
                ReturnToEntry(meal, $"{name} · {total.Kj:N0} kJ");
                return;
            }

            ShowToast($"Logged {name} to {meal} · {total.Kj:N0} kJ");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Could not add", ex.Message, "OK");
        }
    }

    private async void OnDeleteRecipeClicked(object sender, EventArgs e)
    {
        if (_openRecipe is null) return;

        var name = _openRecipe.Name;

        var confirmed = await DisplayAlert(
            "Delete recipe?",
            $"Remove \"{name}\". The ingredients inside it stay in your library.",
            "Delete", "Cancel");

        if (!confirmed) return;

        try
        {
            var id = _openRecipe.Id;

            await CloseRecipeAsync();
            await QcDatabase.Instance.Connection
                .ExecuteAsync("DELETE FROM RecipeIngredient WHERE RecipeId = ?", id);
            await QcDatabase.Instance.Connection.DeleteAsync<Recipe>(id);

            await ReloadAsync();
            ShowToast($"Deleted {name}");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Could not delete", ex.Message, "OK");
        }
    }

    // ===================== Single-entry return =====================

    private async void ReturnToEntry(MealCategory meal, string summary)
    {
        // Adding to a past day has to come back to that day, not to today.
        if (InsertContext.Date is { } day) DateContext.Set(day);

        InsertContext.Clear();

        await Shell.Current.GoToAsync("//entry");
    }

    // ===================== Toast =====================

    private async void ShowToast(string message)
    {
        ToastLabel.Text = message;
        ToastBar.IsVisible = true;

        _toastCts?.Cancel();
        _toastCts?.Dispose();
        _toastCts = new CancellationTokenSource();
        var token = _toastCts.Token;

        try
        {
            await Task.Delay(4000, token);
            ToastBar.IsVisible = false;
        }
        catch (OperationCanceledException)
        {
        }
    }

    // ===================== Add sheet =====================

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
        await SheetOverlay.ShowAsync(LogOverlay, PageContent, LogPanel, 700);
    }

    private void LogAmend()
    {
        LogAmountLabel.Text = _logUsesMl ? "Amount (ml)" : "Amount (g)";
        RecalcLog();
    }

    private async Task CloseLogSheetAsync()
    {
        await SheetOverlay.HideAsync(LogOverlay, PageContent, LogPanel, 700);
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
        UnitGSeg.BackgroundColor = _logUsesMl ? Color.FromArgb("#FFFFFF") : Color.FromArgb("#0072CE");
        UnitGSeg.Stroke = _logUsesMl ? Color.FromArgb("#E2E8F0") : Color.FromArgb("#0072CE");
        UnitGLabel.TextColor = _logUsesMl ? Color.FromArgb("#15202B") : Colors.White;

        UnitMlSeg.BackgroundColor = _logUsesMl ? Color.FromArgb("#0072CE") : Color.FromArgb("#FFFFFF");
        UnitMlSeg.Stroke = _logUsesMl ? Color.FromArgb("#0072CE") : Color.FromArgb("#E2E8F0");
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
            await DisplayAlert("Check the amount", "Enter an amount above zero.", "OK");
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
            await DisplayAlert("Could not log", ex.Message, "OK");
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

        PaintFormUnitChips();
        LoadNutritionTable(food);
        _ = LoadFormLabelChipsAsync(food?.Id ?? 0);

        FormOverlay.IsVisible = true;
        _ = SheetOverlay.ShowAsync(FormOverlay, PageContent, FormPanel, 720);
    }

    private async Task CloseFormAsync()
    {
        await SheetOverlay.HideAsync(FormOverlay, PageContent, FormPanel, 720);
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
        FormUnitGSeg.BackgroundColor = _formUsesMl ? Color.FromArgb("#FFFFFF") : Color.FromArgb("#0072CE");
        FormUnitGSeg.Stroke = _formUsesMl ? Color.FromArgb("#E2E8F0") : Color.FromArgb("#0072CE");
        FormUnitGLabel.TextColor = _formUsesMl ? Color.FromArgb("#15202B") : Colors.White;

        FormUnitMlSeg.BackgroundColor = _formUsesMl ? Color.FromArgb("#0072CE") : Color.FromArgb("#FFFFFF");
        FormUnitMlSeg.Stroke = _formUsesMl ? Color.FromArgb("#0072CE") : Color.FromArgb("#E2E8F0");
        FormUnitMlLabel.TextColor = _formUsesMl ? Colors.White : Color.FromArgb("#15202B");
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
                WidthRequest = 30,
                HeightRequest = 30,
                StrokeThickness = 1,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 15 },
                Padding = new Thickness(0),
                Margin = new Thickness(0, 0, 4, 4),
                BackgroundColor = Color.FromArgb("#E7F1FB"),
                Stroke = Color.FromArgb("#0072CE"),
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
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 15 },
            Padding = new Thickness(11, 6),
            Margin = new Thickness(0, 0, 4, 4),
            BackgroundColor = selected ? Color.FromArgb("#0072CE") : Color.FromArgb("#FFFFFF"),
            Stroke = selected ? Color.FromArgb("#0072CE") : Color.FromArgb("#E2E8F0"),
            Content = new Label
            {
                Text = category.Name,
                FontSize = 12,
                TextColor = selected ? Colors.White : Color.FromArgb("#15202B")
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
            await DisplayAlert("Name required", "Give the ingredient a name.", "OK");
            return;
        }

        try
        {
            var isNew = _formFood is null;
            var food = _formFood ?? new FoodItem();

            food.Name = name;
            food.Brand = FormBrand.Text?.Trim() ?? string.Empty;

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
            await DisplayAlert("Could not save", ex.Message, "OK");
        }
    }

    private async void OnFormDeleteClicked(object sender, EventArgs e)
    {
        if (_formFood is null) return;

        var name = _formFood.Name;

        var confirmed = await DisplayAlert(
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
            await DisplayAlert("Could not delete", ex.Message, "OK");
        }
    }

    // ===================== Location labels manager =====================

    private void OpenLabelManager()
    {
        NewLabelEntry.Text = string.Empty;
        BuildLabelRows();

        LabelOverlay.IsVisible = true;
        _ = SheetOverlay.ShowAsync(LabelOverlay, PageContent, LabelPanel, 620);
    }

    private async Task CloseLabelManagerAsync()
    {
        await SheetOverlay.HideAsync(LabelOverlay, PageContent, LabelPanel, 620);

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
                TextColor = Color.FromArgb("#15202B")
            };

            var countLabel = new Label
            {
                Text = category.IsSystem
                    ? $"System fallback · {count} ingredient{(count == 1 ? "" : "s")}"
                    : $"{count} ingredient{(count == 1 ? "" : "s")}",
                FontSize = 11,
                TextColor = Color.FromArgb("#5C6B7A")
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
                    WidthRequest = 34,
                    HeightRequest = 34,
                    BackgroundColor = Color.FromArgb("#E7F1FB"),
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
                            TextColor = Color.FromArgb("#D32F2F"),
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
                Stroke = Color.FromArgb("#E2E8F0"),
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
            await DisplayAlert("Name required", "Type a label name first.", "OK");
            return;
        }

        if (!await _library.LabelNameIsFreeAsync(name, 0))
        {
            await DisplayAlert("Already exists", $"\"{name}\" is already a label.", "OK");
            return;
        }

        try
        {
            await _library.SaveCategoryAsync(new Category
            {
                Name = name,
                SortOrder = _categories.Count,
                ColourHex = "#0072CE"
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
            await DisplayAlert("Could not add", ex.Message, "OK");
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
            await DisplayAlert("Already exists", $"\"{name}\" is already a label.", "OK");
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
            await DisplayAlert("Could not rename", ex.Message, "OK");
        }
    }

    private async Task DeleteLabelAsync(int categoryId)
    {
        var category = _categories.FirstOrDefault(c => c.Id == categoryId);
        if (category is null) return;

        if (category.IsSystem)
        {
            await DisplayAlert("Bag is protected",
                "The Bag label is the required fallback and cannot be deleted.", "OK");
            return;
        }

        var count = _usage.TryGetValue(categoryId, out var n) ? n : 0;

        var confirmed = await DisplayAlert(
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
            await DisplayAlert("Could not delete", ex.Message, "OK");
        }
    }

    /// <summary>Closes the add-ingredient sheet without logging anything.</summary>
    private void OnLogCancelClicked(object sender, EventArgs e)
    {
        _ = SheetOverlay.HideAsync(LogOverlay, PageContent, LogPanel, 700);
    }
}
