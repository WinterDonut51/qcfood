using QCFood.Data;
using QCFood.Models;
using SQLite;

namespace QCFood.Services;

public sealed class RecipeService
{
    private static SQLiteAsyncConnection Db => QcDatabase.Instance.Connection;

    public async Task<List<Recipe>> GetAllAsync() =>
        await Db.QueryAsync<Recipe>("SELECT * FROM Recipe ORDER BY Name COLLATE NOCASE");

    public async Task<Recipe?> GetAsync(int recipeId) =>
        await Db.Table<Recipe>().FirstOrDefaultAsync(r => r.Id == recipeId);

    public async Task<List<RecipeIngredient>> GetLinesAsync(int recipeId) =>
        await Db.QueryAsync<RecipeIngredient>(
            "SELECT * FROM RecipeIngredient WHERE RecipeId = ? ORDER BY SortOrder", recipeId);

    public async Task<List<(FoodItem Food, RecipeIngredient Line)>> GetContentsAsync(int recipeId)
    {
        var lines = await GetLinesAsync(recipeId);
        var result = new List<(FoodItem, RecipeIngredient)>();

        foreach (var line in lines)
        {
            var food = await Db.Table<FoodItem>()
                .FirstOrDefaultAsync(f => f.Id == line.FoodItemId);

            if (food is not null) result.Add((food, line));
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

        return recipe.Id;
    }

    public async Task DeleteAsync(int recipeId)
    {
        await Db.ExecuteAsync("DELETE FROM RecipeIngredient WHERE RecipeId = ?", recipeId);
        await Db.DeleteAsync<Recipe>(recipeId);
    }
}