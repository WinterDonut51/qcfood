using QCFood.Data;
using QCFood.Models;
using SQLite;

namespace QCFood.Services;

public sealed class LibraryService
{
    private static SQLiteAsyncConnection Db => QcDatabase.Instance.Connection;

    // ---------------- Labels ----------------

    public async Task<List<Category>> GetCategoriesAsync()
    {
        var all = await Db.Table<Category>().ToListAsync();
        return all.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public async Task<Category?> GetBagCategoryAsync()
    {
        var all = await Db.Table<Category>().ToListAsync();
        return all.FirstOrDefault(c => c.IsSystem);
    }

    public async Task<int> SaveCategoryAsync(Category category)
    {
        category.Name = category.Name.Trim();

        if (category.Id == 0) return await Db.InsertAsync(category);
        return await Db.UpdateAsync(category);
    }

    public async Task<bool> LabelNameIsFreeAsync(string name, int ignoreId)
    {
        var all = await Db.Table<Category>().ToListAsync();

        return !all.Any(c =>
            c.Id != ignoreId &&
            string.Equals(c.Name, name, StringComparison.CurrentCultureIgnoreCase));
    }

    public async Task DeleteCategoryAsync(Category category)
    {
        if (category.IsSystem)
            throw new InvalidOperationException(
                "Bag is the required fallback label and cannot be deleted.");

        await Db.ExecuteAsync("DELETE FROM FoodCategoryMap WHERE CategoryId = ?", category.Id);
        await Db.DeleteAsync<Category>(category.Id);
    }

    public async Task<int> CountFoodsInCategoryAsync(int categoryId) =>
        await Db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM FoodCategoryMap WHERE CategoryId = ?", categoryId);

    public async Task<Dictionary<int, int>> GetCategoryUsageAsync()
    {
        var categories = await GetCategoriesAsync();
        var usage = new Dictionary<int, int>();

        foreach (var category in categories)
            usage[category.Id] = await CountFoodsInCategoryAsync(category.Id);

        return usage;
    }

    // ---------------- Ingredients ----------------

    public async Task<int> GetFoodCountAsync() => await Db.Table<FoodItem>().CountAsync();

    public async Task<List<FoodItem>> GetAllFoodsAsync() =>
        await Db.Table<FoodItem>().ToListAsync();

    /// <summary>
    /// Live ingredient ids. Any log entry whose FoodItemId is absent here refers to a
    /// deleted ingredient and is shown as detached: italic, greyed, not editable.
    /// </summary>
    public async Task<HashSet<int>> GetFoodIdSetAsync()
    {
        var rows = await Db.QueryAsync<FoodItem>("SELECT Id FROM FoodItem");
        return rows.Select(r => r.Id).ToHashSet();
    }

    public async Task<List<FoodCategoryMap>> GetAllCategoryMapsAsync() =>
        await Db.Table<FoodCategoryMap>().ToListAsync();

    public async Task<List<FoodItem>> GetFoodsInCategoryAsync(int categoryId) =>
        await Db.QueryAsync<FoodItem>(
            @"SELECT f.* FROM FoodItem f
              INNER JOIN FoodCategoryMap m ON m.FoodItemId = f.Id
              WHERE m.CategoryId = ?
              ORDER BY f.Name COLLATE NOCASE", categoryId);

    public async Task<List<FoodItem>> GetUncategorisedFoodsAsync() =>
        await Db.QueryAsync<FoodItem>(
            @"SELECT f.* FROM FoodItem f
              WHERE NOT EXISTS (SELECT 1 FROM FoodCategoryMap m WHERE m.FoodItemId = f.Id)
              ORDER BY f.Name COLLATE NOCASE");

    public async Task<FoodItem?> GetFoodAsync(int id) =>
        await Db.Table<FoodItem>().FirstOrDefaultAsync(f => f.Id == id);

    public async Task<int> SaveFoodAsync(FoodItem food)
    {
        food.Name = food.Name.Trim();

        if (food.Id == 0)
        {
            food.CreatedUtc = DateTime.UtcNow;
            food.LastUsedUtc = DateTime.UtcNow;
            return await Db.InsertAsync(food);
        }

        return await Db.UpdateAsync(food);
    }

    public async Task DeleteFoodAsync(FoodItem food)
    {
        await Db.ExecuteAsync("DELETE FROM FoodCategoryMap WHERE FoodItemId = ?", food.Id);
        await Db.DeleteAsync<FoodItem>(food.Id);
    }

    public async Task<List<int>> GetCategoryIdsForFoodAsync(int foodItemId)
    {
        var maps = await Db.QueryAsync<FoodCategoryMap>(
            "SELECT * FROM FoodCategoryMap WHERE FoodItemId = ?", foodItemId);

        return maps.Select(m => m.CategoryId).ToList();
    }

    public async Task SetCategoriesForFoodAsync(int foodItemId, IEnumerable<int> categoryIds)
    {
        await Db.ExecuteAsync("DELETE FROM FoodCategoryMap WHERE FoodItemId = ?", foodItemId);

        foreach (var id in categoryIds.Distinct())
            await Db.InsertAsync(new FoodCategoryMap
            {
                FoodItemId = foodItemId,
                CategoryId = id
            });
    }

    // ---------------- Recipes ----------------

    public async Task<List<Recipe>> GetRecipesAsync() =>
        await Db.QueryAsync<Recipe>("SELECT * FROM Recipe ORDER BY Name COLLATE NOCASE");

    public async Task<Recipe?> GetRecipeAsync(int recipeId) =>
        await Db.Table<Recipe>().FirstOrDefaultAsync(r => r.Id == recipeId);

    public async Task<List<RecipeIngredient>> GetIngredientsAsync(int recipeId) =>
        await Db.QueryAsync<RecipeIngredient>(
            "SELECT * FROM RecipeIngredient WHERE RecipeId = ? ORDER BY SortOrder", recipeId);

    public async Task<List<(FoodItem Food, double Grams)>> GetIngredientFoodsAsync(int recipeId)
    {
        var lines = await GetIngredientsAsync(recipeId);
        var result = new List<(FoodItem Food, double Grams)>();

        foreach (var line in lines)
        {
            var food = await GetFoodAsync(line.FoodItemId);
            if (food is not null) result.Add((food, line.Grams));
        }

        return result;
    }
}