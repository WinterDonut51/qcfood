using QCFood.Data;
using QCFood.Models;
using SQLite;

namespace QCFood.Services;

public sealed class RecipeService
{
    private static SQLiteAsyncConnection Db => QcDatabase.Instance.Connection;

    public async Task<List<Recipe>> GetAllAsync()
    {
        return await Db.QueryAsync<Recipe>("SELECT * FROM Recipe ORDER BY Name COLLATE NOCASE");
    }

    public async Task<Recipe?> GetAsync(int recipeId)
    {
        return await Db.Table<Recipe>().FirstOrDefaultAsync(r => r.Id == recipeId);
    }

    public async Task<List<RecipeIngredient>> GetLinesAsync(int recipeId)
    {
        return await Db.QueryAsync<RecipeIngredient>(
            "SELECT * FROM RecipeIngredient WHERE RecipeId = ? ORDER BY SortOrder", recipeId);
    }

    /// <summary>
    /// Ingredients with their foods. One query for the foods, not one per line.
    /// </summary>
    public async Task<List<(FoodItem Food, RecipeIngredient Line)>> GetContentsAsync(int recipeId)
    {
        var lines = await GetLinesAsync(recipeId);

        var result = new List<(FoodItem, RecipeIngredient)>();

        if (lines.Count == 0) return result;

        var ids = string.Join(",", lines.Select(l => l.FoodItemId).Distinct());

        var foods = await Db.QueryAsync<FoodItem>(
            $"SELECT * FROM FoodItem WHERE Id IN ({ids})");

        var lookup = new Dictionary<int, FoodItem>();

        foreach (var food in foods)
        {
            lookup[food.Id] = food;
        }

        foreach (var line in lines)
        {
            if (lookup.TryGetValue(line.FoodItemId, out var food))
            {
                result.Add((food, line));
            }
        }

        return result;
    }

    public async Task<int> SaveAsync(Recipe recipe, IEnumerable<RecipeIngredient> lines)
    {
        recipe.Name = recipe.Name.Trim();

        if (recipe.Id == 0)
        {
            recipe.CreatedUtc = DateTime.UtcNow;
            recipe.LastUsedUtc = DateTime.UtcNow;

            await Db.InsertAsync(recipe);
        }
        else
        {
            await Db.UpdateAsync(recipe);
        }

        await Db.ExecuteAsync("DELETE FROM RecipeIngredient WHERE RecipeId = ?", recipe.Id);

        var order = 0;

        foreach (var line in lines)
        {
            line.Id = 0;
            line.RecipeId = recipe.Id;
            line.SortOrder = order++;

            await Db.InsertAsync(line);
        }

        DataStore.Invalidate();

        return recipe.Id;
    }

    public async Task DeleteAsync(int recipeId)
    {
        await Db.ExecuteAsync("DELETE FROM RecipeIngredient WHERE RecipeId = ?", recipeId);
        await Db.DeleteAsync<Recipe>(recipeId);

        DataStore.Invalidate();
    }
}