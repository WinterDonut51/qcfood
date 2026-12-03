using System.Collections.ObjectModel;
using System.ComponentModel;
using QCFood.Models;

namespace QCFood.ViewModels;

/// <summary>A label chip. Selection is a multi-select toggle; nothing selected means all.</summary>
public sealed class FilterChip : INotifyPropertyChanged
{
    public int? CategoryId { get; init; }
    public string Name { get; init; } = string.Empty;
    public bool IsBag { get; init; }
    public bool IsEdit { get; init; }

    private bool _isSelected;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value) return;
            _isSelected = value;
            Raise(nameof(IsSelected));
            Raise(nameof(BackgroundColor));
            Raise(nameof(StrokeColor));
            Raise(nameof(TextColor));
        }
    }

    public Color BackgroundColor =>
        IsSelected ? Color.FromArgb("#0072CE")
        : IsEdit ? Color.FromArgb("#E7F1FB")
        : Color.FromArgb("#FFFFFF");

    public Color StrokeColor =>
        IsSelected || IsEdit ? Color.FromArgb("#0072CE") : Color.FromArgb("#E2E8F0");

    public Color TextColor =>
        IsSelected ? Color.FromArgb("#FFFFFF")
        : IsEdit ? Color.FromArgb("#0072CE")
        : Color.FromArgb("#15202B");

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Raise(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public static FilterChip FromModel(Category category) => new()
    {
        CategoryId = category.Id,
        Name = category.Name,
        IsBag = category.IsSystem
    };

    public static FilterChip Edit() => new() { Name = "Edit labels", IsEdit = true };
}

/// <summary>
/// One row in the Library. Ingredients show name, "Brand · serving" and the energy for
/// that serving, deliberately matching the shape of an Entry row so the two screens
/// read the same way.
/// </summary>
public sealed class LibraryTile
{
    public bool IsFood { get; init; }
    public bool IsRecipe { get; init; }

    public int FoodId { get; init; }
    public int RecipeId { get; init; }

    public string Name { get; init; } = string.Empty;
    public string Initial { get; init; } = "?";
    public string Subtitle { get; init; } = string.Empty;
    public string EnergyText { get; init; } = string.Empty;
    public double Opacity { get; init; } = 1.0;

    public static LibraryTile FromFood(FoodItem food, bool archived, double serving)
    {
        var grams = serving > 0 ? serving : food.LastConsumedGrams;

        var kj = food.NutritionFor(grams, false).Kj;

        var amount = $"{grams:0} {food.UnitLabel}";

        return new LibraryTile
        {
            IsFood = true,
            FoodId = food.Id,
            Name = food.Name,
            Initial = string.IsNullOrWhiteSpace(food.Name) ? "?" : food.Name[..1].ToUpperInvariant(),
            Subtitle = string.IsNullOrWhiteSpace(food.Brand)
                ? amount
                : $"{food.Brand} · {amount}",
            EnergyText = $"{kj:N0} kJ",
            Opacity = archived ? 0.5 : 1.0
        };
    }

    public static LibraryTile FromRecipe(Recipe recipe) => new()
    {
        IsRecipe = true,
        RecipeId = recipe.Id,
        Name = recipe.Name,
        Initial = string.IsNullOrWhiteSpace(recipe.Name) ? "?" : recipe.Name[..1].ToUpperInvariant(),
        Subtitle = string.IsNullOrWhiteSpace(recipe.Description)
            ? "No method recorded yet"
            : recipe.Description
    };
}

public sealed class LibraryGroup : List<LibraryTile>
{
    public string Title { get; }
    public string Subtitle { get; }

    public bool HasHeader => !string.IsNullOrWhiteSpace(Title);

    public LibraryGroup(string title, string subtitle, IEnumerable<LibraryTile> items) : base(items)
    {
        Title = title;
        Subtitle = subtitle;
    }
}

/// <summary>
/// One line inside a meal card. The name heads the row; the brand leads the caption in
/// front of the amount. A row whose ingredient was deleted stays visible but read-only.
/// </summary>
public sealed class LogRow
{
    public string Name { get; init; } = string.Empty;
    public string Detail { get; init; } = string.Empty;

    /// <summary>
    /// The figure at the right of the row. Energy in kJ normally, protein in grams
    /// while the protein bar is ordering the list, so the number shown is the one
    /// the rows are sorted by.
    /// </summary>
    public string ValueText { get; init; } = string.Empty;

    public string CountText { get; init; } = string.Empty;
    public bool HasCount { get; init; }
    public bool CanCopy { get; init; }
    public bool IsDetached { get; init; }

    /// <summary>Energy for the whole row, used to order rows when a bar is selected.</summary>
    public double Kj { get; init; }

    /// <summary>Protein for the whole row, used to order rows when a bar is selected.</summary>
    public double Protein { get; init; }

    public FontAttributes NameFontAttributes =>
        IsDetached ? FontAttributes.Italic : FontAttributes.None;

    public Color NameColor =>
        IsDetached ? Color.FromArgb("#9AA6B2") : Color.FromArgb("#15202B");

    public Color DetailColor =>
        IsDetached ? Color.FromArgb("#B9C3CD") : Color.FromArgb("#5C6B7A");

    public double RowOpacity => IsDetached ? 0.75 : 1.0;

    /// <summary>The food's icon (chosen, or guessed from the name). Not shown for deleted foods.</summary>
    public QCFood.Services.FoodIcon? Icon { get; init; }

    /// <summary>The link at the end of the row: "Edit" today, "Copy" on a past day.</summary>
    public string ActionText => IsDetached ? string.Empty : CanCopy ? "Copy" : "Edit";

    public IReadOnlyList<FoodLogEntry> Entries { get; init; } = Array.Empty<FoodLogEntry>();

    public int FirstEntryId => Entries.Count > 0 ? Entries[0].Id : 0;

    /// <summary>Test label of the row: "D1.row" for one entry, "D1.rowx" for a repeated (x2) row.</summary>
    public string RowId => Entries.Count > 1 ? "D1.rowx" : "D1.row";

    public double Fat { get; init; }
    public double Carbs { get; init; }

    /// <summary>Value for a sort: 0 energy, 1 protein, 2 fat, 3 carbs.</summary>
    public double ValueFor(int nutrient) => nutrient switch { 1 => Protein, 2 => Fat, 3 => Carbs, _ => Kj };

    /// <summary>Past days: the small inline + before the figure copies the entry to today.</summary>
    public bool ShowCopyPlus => CanCopy;

    public static List<LogRow> BuildGrouped(
        IEnumerable<FoodLogEntry> entries, bool canCopy, HashSet<int> liveFoodIds,
        bool showProtein = false, IReadOnlyDictionary<int, FoodItem>? foods = null, int nutrient = -1)
    {
        if (nutrient < 0) nutrient = showProtein ? 1 : 0;
        var buckets = new List<List<FoodLogEntry>>();
        var index = new Dictionary<string, int>();

        foreach (var entry in entries)
        {
            var key = string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"{entry.SnapshotName}|{entry.IsCooked}|{entry.MeasuredInMl}|{entry.FoodItemId}");

            if (index.TryGetValue(key, out var at))
            {
                buckets[at].Add(entry);
            }
            else
            {
                index[key] = buckets.Count;
                buckets.Add(new List<FoodLogEntry> { entry });
            }
        }

        var rows = new List<LogRow>(buckets.Count);

        foreach (var items in buckets)
        {
            var first = items[0];
            var count = items.Count;

            var raw = first.SnapshotName;
            var split = raw.IndexOf(" · ", StringComparison.Ordinal);

            var name = split > 0 ? raw[..split] : raw;
            var brand = split > 0 ? raw[(split + 3)..] : string.Empty;

            var servings = first.Quantity <= 0 ? 1 : first.Quantity;
            var perServing = first.ConsumedGrams / servings;
            var unit = first.MeasuredInMl ? "ml" : "g";

            // The row shows the total for every entry it groups, so bread logged
            // four times at 70 g reads 280 g rather than one serving's weight.
            var totalGrams = items.Sum(x => x.ConsumedGrams);

            var amount = count == 1 && servings > 1
                ? $"{perServing:0} {unit} × {servings:0.##} = {totalGrams:0} {unit}"
                : $"{totalGrams:0} {unit}";

            var detail = string.IsNullOrWhiteSpace(brand) ? amount : $"{brand} · {amount}";

            if (first.IsCooked) detail += " · cooked";

            var detached = first.FoodItemId is not int id || !liveFoodIds.Contains(id);

            var kj = items.Sum(x => x.CalculatedKj);
            var protein = items.Sum(x => x.CalculatedProtein);
            var fat = items.Sum(x => x.CalculatedFat);
            var carbs = items.Sum(x => x.CalculatedCarbs);

            rows.Add(new LogRow
            {
                Name = name,
                Detail = detail,
                ValueText = nutrient switch
                {
                    1 => $"{protein:0.#} g",
                    2 => $"{fat:0.#} g",
                    3 => $"{carbs:0.#} g",
                    _ => $"{kj:N0} kJ"
                },
                Kj = kj,
                Protein = protein,
                Fat = fat,
                Carbs = carbs,
                CountText = count > 1 ? $"x{count}" : string.Empty,
                HasCount = count > 1,
                CanCopy = canCopy && !detached,
                IsDetached = detached,
                Icon = detached ? null
                    : foods is not null && first.FoodItemId is int fid && foods.TryGetValue(fid, out var food)
                        ? QCFood.Services.FoodIcons.For(food)
                        : QCFood.Services.FoodIcons.Guess(name, brand),
                Entries = items
            });
        }

        return rows;
    }
}

public sealed class MealSection
{
    public MealCategory Meal { get; init; }
    public string Title { get; init; } = string.Empty;

    /// <summary>Header icon: the meal icon, or the nutrient icon while sorted.</summary>
    public int Icon { get; init; }

    /// <summary>True on the one merged card while the day is sorted: shows the round X.</summary>
    public bool IsSorted { get; init; }

    public string AutomationId { get; init; } = string.Empty;
    public string AddId => AutomationId + ".add";
    public string CopyId => AutomationId + ".copy";

    /// <summary>"Copy yesterday's lunch".</summary>
    public string CopyText => $"Copy yesterday's {Meal.ToString().ToLowerInvariant()}";

    public bool ShowNothingLogged => IsEmpty && !CanCopyYesterday;
    public string TotalsLine { get; init; } = string.Empty;

    public bool HasTotals => !string.IsNullOrWhiteSpace(TotalsLine);
    public bool CanAddFood { get; init; }

    /// <summary>Shown beside the title when this meal is empty and yesterday's had food.</summary>
    public bool CanCopyYesterday { get; init; }

    /// <summary>True when the meal has no entries (shows "Nothing logged").</summary>
    public bool IsEmpty { get; init; }

    public ObservableCollection<LogRow> Rows { get; } = new();
}