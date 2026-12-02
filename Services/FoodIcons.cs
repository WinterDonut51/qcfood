using System.Text.RegularExpressions;
using QCFood.Models;

namespace QCFood.Services;

/// <summary>One food icon: number, name, category index, match words and its two layers.</summary>
public sealed record FoodIcon(int Id, string Name, int Category, string Keywords, string Body, string Detail)
{
    public string[] Words { get; } = Keywords.Split('|', StringSplitOptions.RemoveEmptyEntries);
}

/// <summary>
/// Picks a food's icon. FoodItem.IconId 0 means "automatic": the icon is guessed from the
/// name every time, so it follows a rename. Any other value is the owner's own choice.
/// </summary>
public static partial class FoodIcons
{
    private static Dictionary<int, FoodIcon>? _byId;

    public static FoodIcon? Find(int id)
    {
        _byId ??= All.ToDictionary(i => i.Id);
        return _byId.TryGetValue(id, out var icon) ? icon : null;
    }

    /// <summary>The icon to draw for a food: its chosen icon, else the best guess, else none.</summary>
    public static FoodIcon? For(FoodItem food) =>
        food.IconId > 0 ? Find(food.IconId) : Guess(food.Name, food.Brand);

    /// <summary>
    /// Best guess from the words in the name. The longest matching phrase wins, so
    /// "Cottage Cheese" beats "cheese" and "Taco Shells" beats "shells". Whole words only
    /// (a trailing s or es is allowed), so "bar" never matches "barramundi". The brand is
    /// only tried when the name finds nothing.
    /// </summary>
    public static FoodIcon? Guess(string? name, string? brand = null) =>
        BestMatch(name) ?? BestMatch(brand);

    private static FoodIcon? BestMatch(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        var clean = " " + Regex.Replace(text.ToLowerInvariant(), "[^a-z0-9]+", " ").Trim() + " ";

        FoodIcon? best = null;
        var bestLength = 0;

        foreach (var icon in All)
        {
            foreach (var word in icon.Words)
            {
                var w = Regex.Replace(word, "[^a-z0-9]+", " ").Trim();
                if (w.Length <= bestLength) continue;

                if (clean.Contains(" " + w + " ") || clean.Contains(" " + w + "s ") || clean.Contains(" " + w + "es "))
                {
                    best = icon;
                    bestLength = w.Length;
                }
            }
        }

        return best;
    }

    /// <summary>Icons whose name, words or category contain the search text.</summary>
    public static IEnumerable<FoodIcon> Search(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return All;

        var q = text.Trim().ToLowerInvariant();
        return All.Where(i =>
            i.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            i.Words.Any(w => w.Contains(q)) ||
            Categories[i.Category].Contains(q, StringComparison.OrdinalIgnoreCase));
    }
}
