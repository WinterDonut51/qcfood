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
        if (DataStore.TryGetCategories(out var cached))
        {
            return cached;
        }

        var all = await Db.Table<Category>().ToListAsync();

        var ordered = all
            .OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        DataStore.SetCategories(ordered);

        return ordered;
    }

    public async Task<Category?> GetBagCategoryAsync()
    {
        var all = await GetCategoriesAsync();

        return all.FirstOrDefault(c => c.IsSystem);
    }

    public async Task SaveCategoryAsync(Category category)
    {
        category.Name = category.Name.Trim();

        if (category.Id == 0)
        {
            await Db.InsertAsync(category);
        }
        else
        {
            await Db.UpdateAsync(category);
        }

        DataStore.Invalidate();
    }

    public async Task<bool> LabelNameIsFreeAsync(string name, int ignoreId)
    {
        var all = await GetCategoriesAsync();

        return !all.Any(c =>
            c.Id != ignoreId &&
            string.Equals(c.Name, name, StringComparison.CurrentCultureIgnoreCase));
    }

    public async Task DeleteCategoryAsync(Category category)
    {
        if (category.IsSystem)
        {
            throw new InvalidOperationException(
                "Bag is the required fallback label and cannot be deleted.");
        }

        await Db.ExecuteAsync("DELETE FROM FoodCategoryMap WHERE CategoryId = ?", category.Id);
        await Db.DeleteAsync<Category>(category.Id);

        DataStore.Invalidate();
    }

    public async Task<int> CountFoodsInCategoryAsync(int categoryId)
    {
        return await Db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM FoodCategoryMap WHERE CategoryId = ?", categoryId);
    }

    /// <summary>Label usage in a single grouped read, not one COUNT per label.</summary>
    public async Task<Dictionary<int, int>> GetCategoryUsageAsync()
    {
        if (DataStore.TryGetCategoryUsage(out var cached))
        {
            return cached;
        }

        var maps = await Db.QueryAsync<FoodCategoryMap>("SELECT * FROM FoodCategoryMap");

        var usage = new Dictionary<int, int>();

        foreach (var group in maps.GroupBy(m => m.CategoryId))
        {
            usage[group.Key] = group.Count();
        }

        DataStore.SetCategoryUsage(usage);

        return usage;
    }

    // ---------------- Ingredients ----------------

    public async Task<int> GetFoodCountAsync()
    {
        return await Db.Table<FoodItem>().CountAsync();
    }

    public async Task<List<FoodItem>> GetAllFoodsAsync()
    {
        if (DataStore.TryGetFoods(out var cached))
        {
            return cached;
        }

        var all = await Db.Table<FoodItem>().ToListAsync();

        DataStore.SetFoods(all);

        return all;
    }

    /// <summary>
    /// Live ingredient ids. A log entry whose FoodItemId is absent here refers to
    /// a deleted ingredient and is shown as detached. Cached, because Entry asks
    /// for this on every visit.
    /// </summary>
    public async Task<HashSet<int>> GetFoodIdSetAsync()
    {
        if (DataStore.TryGetFoodIds(out var cached))
        {
            return cached;
        }

        var rows = await Db.QueryAsync<FoodItem>("SELECT Id FROM FoodItem");

        var ids = rows.Select(r => r.Id).ToHashSet();

        DataStore.SetFoodIds(ids);

        return ids;
    }

    public async Task<List<FoodCategoryMap>> GetAllCategoryMapsAsync()
    {
        return await Db.Table<FoodCategoryMap>().ToListAsync();
    }

    public async Task<List<FoodItem>> GetFoodsInCategoryAsync(int categoryId)
    {
        return await Db.QueryAsync<FoodItem>(
            @"SELECT f.* FROM FoodItem f
              INNER JOIN FoodCategoryMap m ON m.FoodItemId = f.Id
              WHERE m.CategoryId = ?
              ORDER BY f.Name COLLATE NOCASE", categoryId);
    }

    public async Task<List<FoodItem>> GetUncategorisedFoodsAsync()
    {
        return await Db.QueryAsync<FoodItem>(
            @"SELECT f.* FROM FoodItem f
              WHERE NOT EXISTS (SELECT 1 FROM FoodCategoryMap m WHERE m.FoodItemId = f.Id)
              ORDER BY f.Name COLLATE NOCASE");
    }

    public async Task<FoodItem?> GetFoodAsync(int id)
    {
        return await Db.Table<FoodItem>().FirstOrDefaultAsync(f => f.Id == id);
    }

    public async Task SaveFoodAsync(FoodItem food)
    {
        food.Name = food.Name.Trim();

        if (food.Id == 0)
        {
            food.CreatedUtc = DateTime.UtcNow;
            food.LastUsedUtc = DateTime.UtcNow;

            await Db.InsertAsync(food);
        }
        else
        {
            await Db.UpdateAsync(food);
        }

        DataStore.Invalidate();
    }

    public async Task DeleteFoodAsync(FoodItem food)
    {
        await Db.ExecuteAsync("DELETE FROM FoodCategoryMap WHERE FoodItemId = ?", food.Id);
        await Db.DeleteAsync<FoodItem>(food.Id);

        DataStore.Invalidate();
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
        {
            await Db.InsertAsync(new FoodCategoryMap
            {
                FoodItemId = foodItemId,
                CategoryId = id
            });
        }

        DataStore.Invalidate();
    }

    // ---------------- Recipes ----------------

    public async Task<List<Recipe>> GetRecipesAsync()
    {
        return await Db.QueryAsync<Recipe>("SELECT * FROM Recipe ORDER BY Name COLLATE NOCASE");
    }

    public async Task<Recipe?> GetRecipeAsync(int recipeId)
    {
        return await Db.Table<Recipe>().FirstOrDefaultAsync(r => r.Id == recipeId);
    }

    public async Task<List<RecipeIngredient>> GetIngredientsAsync(int recipeId)
    {
        return await Db.QueryAsync<RecipeIngredient>(
            "SELECT * FROM RecipeIngredient WHERE RecipeId = ? ORDER BY SortOrder", recipeId);
    }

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