using System.Globalization;
using QCFood.Data;
using QCFood.Models;
using QCFood.Services;

namespace QCFood.Pages;

[QueryProperty(nameof(RecipeId), "recipeId")]
[QueryProperty(nameof(Sheet), "sheet")]
public partial class RecipeEditorPage : ContentPage
{
    private readonly RecipeService _recipes = new();
    private readonly LibraryService _library = new();
    private readonly LogService _log = new();

    private Recipe? _recipe;
    private List<FoodItem> _allFoods = new();
    private bool _loaded;

    private readonly List<LineState> _lines = new();

    private sealed class LineState
    {
        public FoodItem Food { get; init; } = new();
        public RecipeIngredient Row { get; init; } = new();
    }

    public int RecipeId { get; set; }

    public string? Sheet { get; set; }

    public RecipeEditorPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_loaded) return;
        _loaded = true;

        try
        {
            await QcDatabase.Instance.InitializeAsync();

            _allFoods = await _library.GetAllFoodsAsync();

            if (RecipeId > 0)
                await LoadAsync(RecipeId);
            else
                Title = "New recipe";

            RenderLines();
            QCFood.Controls.TestTrace.Page(this, "recipe-editor");

            if (Sheet == "picker") OnAddIngredient(this, new TappedEventArgs(null));
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Could not load", ex.ToString(), "OK");
        }
    }

    private async Task LoadAsync(int recipeId)
    {
        var recipe = await _recipes.GetAsync(recipeId);

        if (recipe is null)
        {
            Title = "New recipe";
            return;
        }

        _recipe = recipe;

        Title = "Edit recipe";
        DeleteButton.IsVisible = true;

        NameEntry.Text = recipe.Name;
        MethodEditor.Text = recipe.Description;

        var contents = await _recipes.GetContentsAsync(recipeId);

        _lines.Clear();

        foreach (var (food, line) in contents)
            _lines.Add(new LineState { Food = food, Row = line });
    }

    // ===================== Ingredient lines =====================

    private void RenderLines()
    {
        LineRows.Children.Clear();

        foreach (var state in _lines)
        {
            LineRows.Children.Add(MakeLineRow(state));
        }

        LinesCard.IsVisible = _lines.Count > 0;
        EmptyHint.IsVisible = _lines.Count == 0;

        RecalcTotals();
    }

    private View MakeLineRow(LineState state)
    {
        var food = state.Food;
        var row = state.Row;

        var name = new Label
        {
            Text = food.Name,
            FontSize = 14,
            TextColor = Color.FromArgb("#1C1C1E"),
            LineBreakMode = LineBreakMode.TailTruncation,
            VerticalOptions = LayoutOptions.Center
        };

        var grams = new Entry
        {
            Text = row.Grams.ToString("0.##"),
            Keyboard = Keyboard.Numeric,
            FontSize = 14,
            WidthRequest = 64,
            HeightRequest = 32,
            HorizontalTextAlignment = TextAlignment.End,
            BackgroundColor = Colors.Transparent,
            TextColor = Color.FromArgb("#1C1C1E"),
            VerticalOptions = LayoutOptions.Center
        };

        grams.TextChanged += (_, e) =>
        {
            row.Grams = ParseNumber(e.NewTextValue);
            RecalcTotals();
        };

        var unit = new Label
        {
            Text = food.UnitLabel,
            FontSize = 13,
            TextColor = Color.FromArgb("#737373"),
            WidthRequest = 20,
            VerticalOptions = LayoutOptions.Center
        };

        var remove = new Label
        {
            AutomationId = "R2.7.del",
            Text = "\u00D7",
            FontSize = 16,
            WidthRequest = 24,
            TextColor = Color.FromArgb("#E5484D"),
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalOptions = LayoutOptions.Center
        };

        var removeTap = new TapGestureRecognizer();
        removeTap.Tapped += (_, _) =>
        {
            _lines.Remove(state);
            RenderLines();
        };
        remove.GestureRecognizers.Add(removeTap);

        var grid = new Grid { ColumnSpacing = 6 };
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

        grid.Children.Add(name);

        Grid.SetColumn(grams, 1);
        grid.Children.Add(grams);

        Grid.SetColumn(unit, 2);
        grid.Children.Add(unit);

        Grid.SetColumn(remove, 3);
        grid.Children.Add(remove);

        return new Border
        {
            Padding = new Thickness(0, 4),
            BackgroundColor = Colors.Transparent,
            StrokeThickness = 0,
            Content = grid
        };
    }

    private void RecalcTotals()
    {
        var totals = NutritionTotals.Zero;

        foreach (var state in _lines)
            totals += state.Food.NutritionFor(state.Row.Grams, state.Row.IsCooked);

        TotalKj.Text = $"{totals.Kj:N0} kJ";
        TotalProtein.Text = $"{totals.Protein:0.#} g";
        TotalFat.Text = $"{totals.Fat:0.#} g";
        TotalCarbs.Text = $"{totals.Carbs:0.#} g";
    }

    // ===================== Ingredient picker =====================

    private void OnAddIngredient(object sender, TappedEventArgs e)
    {
        PickerSearch.Text = string.Empty;
        RenderPicker(null);

        PickerOverlay.Opacity = 0;
        PickerOverlay.IsVisible = true;
        _ = PickerOverlay.FadeToAsync(1, 170, Easing.CubicOut);
        Console.WriteLine("QCFOOD sheet open R3");
        QCFood.Controls.TestTrace.Positions(this, 400);
    }

    private void OnPickerDone(object sender, EventArgs e)
    {
        PickerOverlay.IsVisible = false;
        PickerOverlay.Opacity = 1;
        Console.WriteLine("QCFOOD sheet closed R3");
        QCFood.Controls.TestTrace.Positions(this, 300);
    }

    private void OnPickerSearchChanged(object sender, TextChangedEventArgs e) =>
        RenderPicker(e.NewTextValue);

    private void RenderPicker(string? term)
    {
        PickerRows.Children.Clear();

        var items = _allFoods.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(term))
        {
            items = items.Where(f =>
                f.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                f.Brand.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var food in items.OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            var captured = food;

            var name = new Label
            {
                Text = food.Name,
                FontSize = 14,
                TextColor = Color.FromArgb("#1C1C1E"),
                LineBreakMode = LineBreakMode.TailTruncation
            };

            var serving = food.LastConsumedGrams > 0
                ? food.LastConsumedGrams
                : food.DefaultServingGrams;

            var sub = new Label
            {
                Text = string.IsNullOrWhiteSpace(food.Brand)
                    ? $"{serving:0} {food.UnitLabel}"
                    : $"{food.Brand} · {serving:0} {food.UnitLabel}",
                FontSize = 12,
                TextColor = Color.FromArgb("#737373"),
                LineBreakMode = LineBreakMode.TailTruncation
            };

            var stack = new VerticalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center };
            stack.Children.Add(name);
            stack.Children.Add(sub);

            var add = new Label
            {
                Text = "+",
                FontSize = 19,
                FontAttributes = FontAttributes.Bold,
                WidthRequest = 28,
                TextColor = Color.FromArgb("#6D4AFF"),
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalOptions = LayoutOptions.Center
            };

            var grid = new Grid { ColumnSpacing = 8 };
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

            grid.Children.Add(stack);
            Grid.SetColumn(add, 1);
            grid.Children.Add(add);

            var wrapper = new Border
            {
                AutomationId = "R3.row",
                Padding = new Thickness(0, 7),
                BackgroundColor = Colors.Transparent,
                StrokeThickness = 0,
                Content = grid
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await AppendAsync(captured);
            wrapper.GestureRecognizers.Add(tap);

            PickerRows.Children.Add(wrapper);
        }
    }

    private async Task AppendAsync(FoodItem food)
    {
        if (_lines.Any(l => l.Food.Id == food.Id))
        {
            await DisplayAlertAsync("Already added", $"{food.Name} is already in this recipe.", "OK");
            return;
        }

        var grams = await _log.GetMostCommonServingAsync(food);

        if (grams <= 0) grams = food.DefaultServingGrams > 0 ? food.DefaultServingGrams : 100;

        _lines.Add(new LineState
        {
            Food = food,
            Row = new RecipeIngredient
            {
                FoodItemId = food.Id,
                Grams = grams
            }
        });

        RenderLines();
    }

    // ===================== Save and delete =====================

    private async void OnSave(object sender, EventArgs e)
    {
        var name = NameEntry.Text?.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlertAsync("Name required", "Give the recipe a name.", "OK");
            return;
        }

        if (_lines.Count == 0)
        {
            await DisplayAlertAsync("No ingredients", "Add at least one ingredient.", "OK");
            return;
        }

        try
        {
            var recipe = _recipe ?? new Recipe();

            recipe.Name = name;
            recipe.Description = MethodEditor.Text?.Trim() ?? string.Empty;
            recipe.DefaultServingGrams = _lines.Sum(l => l.Row.Grams);

            await _recipes.SaveAsync(recipe, _lines.Select(l => l.Row));

            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Could not save", ex.Message, "OK");
        }
    }

    private async void OnDelete(object sender, EventArgs e)
    {
        if (_recipe is null) return;

        var confirmed = await DisplayAlertAsync(
            "Delete recipe?",
            $"Remove \"{_recipe.Name}\". The ingredients stay in your library.",
            "Delete", "Cancel");

        if (!confirmed) return;

        try
        {
            await _recipes.DeleteAsync(_recipe.Id);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Could not delete", ex.Message, "OK");
        }
    }

    private static double ParseNumber(string? text)
    {
        var clean = text?.Trim().Replace(',', '.') ?? string.Empty;

        if (!double.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out var value))
            return 0;

        return value < 0 ? 0 : value;
    }
}