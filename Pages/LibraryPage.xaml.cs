using System.Collections.ObjectModel;
using System.Globalization;
using QCFood.Controls;
using QCFood.Data;
using QCFood.Models;
using QCFood.Services;
using Microsoft.Maui.Layouts;
using QCFood.ViewModels;
using QCFood.Resources.Styles;

namespace QCFood.Pages;

public partial class LibraryPage : ContentPage, IQueryAttributable
{
    private const int ArchiveAfterDays = 30;

    private string? _pendingSheet;

    private readonly TabHost _tabs;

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
        _tabs = TabHost.Attach(this, "library");
        _tabs.Create.NewIngredient = () => { OpenForm(null); return Task.CompletedTask; };
        FoodsToggle.SetLabels("Ingredients", "Recipes");
        FoodsToggle.SelectionChanged += (_, i) => SetMode(i == 0);
        LogCookedToggle.SelectionChanged += (_, i) => { _logCooked = i == 1; RecalcLog(); };
        LogCookedToggle.SetLabels("Raw", "Cooked");
        LogMealToggle.SetLabels("Breakfast", "Lunch", "Dinner", "Snacks");
        LogMealToggle.SelectionChanged += (_, i) =>
        {
            _logMeal = Meals.All[Math.Clamp(i, 0, 3)];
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

            TestTrace.Page(this, IsFoodMode ? "library" : "library-recipes");

            await OpenPendingSheetAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Database error", ex.ToString(), "OK");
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

            case "new":      // Create > New ingredient
                SetMode(foodMode: true);
                OpenForm(null);
                break;

            case "log":      // Create > Log food (C2 arrives in step 5)
            case "search":   // from the Today search bar
                SetMode(foodMode: true);
                OnOpenSearch(this, null!);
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
            await DisplayAlertAsync("Cannot copy", "That ingredient is no longer in the library.", "OK");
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
        SheetOverlay.HideNow(IconOverlay);
        SheetOverlay.HideNow(LabelOverlay);
        SheetOverlay.HideNow(RecipeOverlay);
        SheetOverlay.HideNow(FormOverlay);
        SheetOverlay.HideNow(LogOverlay);
        SheetOverlay.HideNow(SearchOverlay);
    }
    protected override bool OnBackButtonPressed()
    {
        if (_tabs.CloseCreate()) return true;
        if (IconOverlay.IsVisible) { _ = CloseIconPickerAsync(); return true; }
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

    private void SetMode(bool foodMode)
    {
        IsFoodMode = foodMode;
        FoodsToggle.SelectedIndex = foodMode ? 0 : 1;
        RenderChips();
        Rebuild();
        Console.WriteLine($"QCFOOD library mode={(foodMode ? "foods" : "recipes")}");
        TestTrace.Positions(this, 700);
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
            AutomationId = chip.IsBag ? "L1.5.bag" : "L1.5.chip",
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
        TestTrace.Positions(this, 500);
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
        Console.WriteLine("QCFOOD sheet open L1.search");

        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(150), () => QuickSearch.Focus());
    }

    private void CloseSearch()
    {
        SearchOverlay.IsVisible = false;
        SearchOverlay.Opacity = 1;
        QuickSearch.Unfocus();
        Console.WriteLine("QCFOOD sheet closed L1.search");
        TestTrace.Positions(this, 300);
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
        Console.WriteLine($"QCFOOD library rows={fresh.Count + stale.Count} all={_allSelected}"); // read by tools\uitest.ps1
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
                TextColor = Color.FromArgb("#1C1C1E"),
                LineBreakMode = LineBreakMode.TailTruncation
            };

            var sub = new Label
            {
                Text = subtitle,
                FontSize = 12,
                TextColor = Color.FromArgb("#737373"),
                LineBreakMode = LineBreakMode.TailTruncation
            };

            var stack = new VerticalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center };
            stack.Children.Add(name);
            stack.Children.Add(sub);

            var energy = new Label
            {
                Text = $"{kj:N0} kJ",
                FontSize = 14,
                TextColor = Color.FromArgb("#1C1C1E"),
                VerticalOptions = LayoutOptions.Center
            };

            var row = new Grid { ColumnSpacing = 10 };
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

            row.Children.Add(RowIcon(food));
            Grid.SetColumn(stack, 1);
            row.Children.Add(stack);
            Grid.SetColumn(energy, 2);
            row.Children.Add(energy);

            var wrapper = new Border
            {
                AutomationId = archived ? "L1.7.old" : "L1.7.row",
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
                TextColor = Color.FromArgb("#1C1C1E"),
                LineBreakMode = LineBreakMode.TailTruncation
            };

            var sub = new Label
            {
                Text = string.IsNullOrWhiteSpace(recipe.Description)
                    ? "No method recorded yet"
                    : recipe.Description,
                FontSize = 12,
                TextColor = Color.FromArgb("#737373"),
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
                TextColor = Color.FromArgb("#737373"),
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
                AutomationId = "L2.1.row",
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
        await SheetOverlay.ShowAsync(RecipeOverlay, RecipePanel, 700);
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
                BackgroundColor = Color.FromArgb("#F0EBFF"),
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
                HeightRequest = 40,
                Content = new Label
                {
                    Text = initial,
                    FontSize = 16,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = QcPalette.Accent,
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
                TextColor = Color.FromArgb("#737373"),
                HorizontalTextAlignment = TextAlignment.Center
            });

            var tile = new Border
            {
                AutomationId = "R1.4.tile",
                BackgroundColor = Color.FromArgb("#FFFFFF"),
                Stroke = Color.FromArgb("#E6E6E6"),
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
        await SheetOverlay.HideAsync(RecipeOverlay, RecipePanel, 700);
        _openRecipe = null;
        _openIngredients.Clear();
    }

    private async void OnLogRecipeClicked(object sender, EventArgs e)
    {
        if (_openRecipe is null || _openIngredients.Count == 0)
        {
            await DisplayAlertAsync("Nothing to add", "This recipe has no linked ingredients.", "OK");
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
            await DisplayAlertAsync("Could not add", ex.Message, "OK");
        }
    }

    private async void OnDeleteRecipeClicked(object sender, EventArgs e)
    {
        if (_openRecipe is null) return;

        var name = _openRecipe.Name;

        var confirmed = await DisplayAlertAsync(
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
            await DisplayAlertAsync("Could not delete", ex.Message, "OK");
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

}
