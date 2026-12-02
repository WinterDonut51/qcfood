using QCFood.Models;
using SQLite;

namespace QCFood.Data;

public sealed class QcDatabase
{
    /// <summary>
    /// v7 replaces the sample ingredients with the Coles product set, and clears the
    /// demo recipe and demo history so they are rebuilt against the new items.
    /// v8 adds FoodItem.IconId. Additive only: CreateTableAsync adds the column with 0
    /// (automatic icon) for every existing row, and nothing is deleted.
    /// </summary>
    public const int CurrentSchemaVersion = 8;

    private const string DemoSeededKey = "qc_demo_seeded";

    public static QcDatabase Instance { get; } = new();

    private readonly SemaphoreSlim _gate = new(1, 1);
    private SQLiteAsyncConnection? _connection;
    private bool _ready;

    private QcDatabase() { }

    public SQLiteAsyncConnection Connection =>
        _connection ?? throw new InvalidOperationException(
            "QcDatabase.InitializeAsync() must complete before the connection is used.");

    public static string DatabasePath =>
        Path.Combine(FileSystem.AppDataDirectory, "qcfood.db3");

    public async Task InitializeAsync()
    {
        if (_ready) return;

        await _gate.WaitAsync();
        try
        {
            if (_ready) return;

            BackupBeforeUpgrade();

            _connection = new SQLiteAsyncConnection(
                DatabasePath,
                SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex);

            await _connection.ExecuteScalarAsync<string>("PRAGMA journal_mode=WAL;");
            await _connection.ExecuteAsync("PRAGMA synchronous=NORMAL;");
            await _connection.ExecuteAsync("PRAGMA foreign_keys=ON;");

            await _connection.CreateTableAsync<SchemaInfo>();
            await _connection.CreateTableAsync<Category>();
            await _connection.CreateTableAsync<FoodCategoryMap>();
            await _connection.CreateTableAsync<FoodItem>();
            await _connection.CreateTableAsync<Recipe>();
            await _connection.CreateTableAsync<RecipeIngredient>();
            await _connection.CreateTableAsync<FoodLogEntry>();
            await _connection.CreateTableAsync<DailyTarget>();

            await MigrateAsync();
            await SeedAsync();
            await EnsureDemoAsync();
            await CheckpointAsync();

            _ready = true;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Once per schema version, before the database is opened, copies qcfood.db3 and its
    /// -wal / -shm files to qcfood.db3.pre-v{N}. The files are closed at this point, so the
    /// copy is complete. Never overwrites an earlier copy; never deletes anything.
    /// </summary>
    private static void BackupBeforeUpgrade()
    {
        try
        {
            if (!File.Exists(DatabasePath)) return;

            var target = $"{DatabasePath}.pre-v{CurrentSchemaVersion}";
            if (File.Exists(target)) return;

            foreach (var suffix in new[] { "-wal", "-shm" })
            {
                if (File.Exists(DatabasePath + suffix))
                    File.Copy(DatabasePath + suffix, target + suffix, overwrite: false);
            }

            File.Copy(DatabasePath, target, overwrite: false);
        }
        catch (IOException)
        {
            // A failed copy must not stop the app opening; the upgrade itself is additive.
        }
    }

    /// <summary>
    /// Once per start-up, folds the write-ahead log back into qcfood.db3 and truncates it
    /// (PLAN.txt 4.3). The phone's -wal had grown to 4,120,032 bytes. Every committed row is
    /// kept: a checkpoint copies pages into the main file and changes no data. A failure is
    /// harmless, because the log stays valid and SQLite simply keeps using it.
    /// </summary>
    private async Task CheckpointAsync()
    {
        try
        {
            await _connection!.ExecuteScalarAsync<int>("PRAGMA wal_checkpoint(TRUNCATE);");
        }
        catch (SQLiteException)
        {
        }
    }

    private async Task MigrateAsync()
    {
        var db = _connection!;
        var info = await db.Table<SchemaInfo>().FirstOrDefaultAsync();

        if (info is null)
        {
            await db.InsertAsync(new SchemaInfo
            {
                Id = 1,
                Version = CurrentSchemaVersion,
                UpdatedUtc = DateTime.UtcNow
            });
            return;
        }

        if (info.Version >= CurrentSchemaVersion) return;

        if (info.Version < 2)
        {
            await db.ExecuteAsync("UPDATE FoodLogEntry SET MealCategory = 2 WHERE MealCategory = 3");
        }

        if (info.Version < 3)
        {
            await db.ExecuteAsync(
                @"DELETE FROM FoodCategoryMap
                  WHERE CategoryId IN (SELECT Id FROM Category WHERE Name = 'Recipes')");

            await db.ExecuteAsync(
                "DELETE FROM Category WHERE Name = 'Recipes' AND IsSystem = 0");
        }

        if (info.Version < 7)
        {
            // Replace the sample ingredient set. Demo rows are rebuilt below; real log
            // entries are left alone and will show as detached against the new library.
            await db.ExecuteAsync("DELETE FROM FoodCategoryMap");
            await db.ExecuteAsync("DELETE FROM FoodItem");
            await db.ExecuteAsync("DELETE FROM RecipeIngredient");
            await db.ExecuteAsync("DELETE FROM Recipe");
            await db.ExecuteAsync("DELETE FROM FoodLogEntry WHERE IsDemo = 1");
            await db.ExecuteAsync("DELETE FROM DailyTarget WHERE IsDemo = 1");

            Preferences.Default.Set(DemoSeededKey, false);
        }

        info.Version = CurrentSchemaVersion;
        info.UpdatedUtc = DateTime.UtcNow;
        await db.UpdateAsync(info);
    }

    private async Task SeedDemoRecipeAsync()
    {
        var db = _connection!;

        if (await db.Table<Recipe>().CountAsync() > 0) return;

        var foods = await db.Table<FoodItem>().OrderBy(f => f.Id).Take(3).ToListAsync();
        if (foods.Count < 2) return;

        var recipe = new Recipe
        {
            Name = "Demo recipe",
            Description =
                "Sample recipe so the layout can be judged. The ingredients are real cards from " +
                "your library. Tap one to log it with the grams shown.",
            DefaultServingGrams = foods.Sum(f => f.LastConsumedGrams > 0 ? f.LastConsumedGrams : 100),
            CreatedUtc = DateTime.UtcNow,
            LastUsedUtc = DateTime.UtcNow
        };

        await db.InsertAsync(recipe);

        var order = 0;

        foreach (var food in foods)
        {
            await db.InsertAsync(new RecipeIngredient
            {
                RecipeId = recipe.Id,
                FoodItemId = food.Id,
                Grams = food.LastConsumedGrams > 0 ? food.LastConsumedGrams : 100,
                SortOrder = order++
            });
        }
    }

    private async Task EnsureDemoAsync()
    {
        if (Preferences.Default.Get(DemoSeededKey, false)) return;

        var db = _connection!;

        var foods = await db.Table<FoodItem>().ToListAsync();
        if (foods.Count == 0) return;

        var today = DateTime.Today;
        var seeded = 0;

        for (var offset = 24; offset >= 1; offset--)
        {
            var day = today.AddDays(-offset);

            var existing = await db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM FoodLogEntry WHERE Timestamp >= ? AND Timestamp < ?",
                day, day.AddDays(1));

            if (existing > 0)
            {
                seeded++;
                continue;
            }

            var rng = new Random(day.Year * 977 + day.DayOfYear * 31);
            var totals = NutritionTotals.Zero;

            var slots = new List<MealCategory> { MealCategory.Breakfast };
            if (rng.NextDouble() > 0.15) slots.Add(MealCategory.Lunch);
            if (rng.NextDouble() > 0.20) slots.Add(MealCategory.Dinner);

            foreach (var meal in slots)
            {
                var items = rng.Next(1, 3);

                for (var i = 0; i < items; i++)
                {
                    var food = foods[rng.Next(foods.Count)];

                    var basis = food.LastConsumedGrams > 0
                        ? food.LastConsumedGrams
                        : (food.DefaultServingGrams > 0 ? food.DefaultServingGrams : 100);

                    var grams = Math.Round(basis * (0.6 + rng.NextDouble() * 0.9) / 5.0) * 5.0;
                    if (grams < 5) grams = 5;

                    var portion = food.NutritionFor(grams, false);

                    var hour = meal switch
                    {
                        MealCategory.Breakfast => 7 + rng.Next(0, 2),
                        MealCategory.Lunch => 12 + rng.Next(0, 2),
                        _ => 18 + rng.Next(0, 2)
                    };

                    await db.InsertAsync(new FoodLogEntry
                    {
                        FoodItemId = food.Id,
                        SnapshotName = food.DisplayName,
                        Timestamp = day.AddHours(hour).AddMinutes(rng.Next(0, 59)),
                        MealCategory = meal,
                        ConsumedGrams = grams,
                        Quantity = 1,
                        MeasuredInMl = food.UsesMillilitres,
                        IsCooked = false,
                        CalculatedKj = portion.Kj,
                        CalculatedProtein = portion.Protein,
                        CalculatedFat = portion.Fat,
                        CalculatedCarbs = portion.Carbs,
                        IsDemo = true
                    });

                    totals += portion;
                }
            }

            if (totals.Kj <= 0)
            {
                seeded++;
                continue;
            }

            var kjFactor = 0.80 + rng.NextDouble() * 0.45;
            var proteinFactor = 0.82 + rng.NextDouble() * 0.43;

            var goalKj = Math.Max(1200, Math.Round(totals.Kj * kjFactor / 100) * 100);
            var goalProtein = Math.Max(40, Math.Round(totals.Protein * proteinFactor / 5) * 5);

            var hasGoal = await db.Table<DailyTarget>()
                .Where(t => t.Date == day).CountAsync();

            if (hasGoal == 0)
            {
                await db.InsertAsync(new DailyTarget
                {
                    Date = day,
                    EnergyKj = goalKj,
                    ProteinG = goalProtein,
                    FatG = Math.Max(30, Math.Round(goalProtein * 0.5)),
                    CarbsG = 230,
                    IsDemo = true
                });
            }

            seeded++;
        }

        Preferences.Default.Set(DemoSeededKey, seeded > 0);
    }

    private static readonly (string Name, int SortOrder, bool IsSystem)[] DefaultCategories =
    {
        ("Meat",          0, false),
        ("Fridge",        1, false),
        ("Freezer",       2, false),
        ("Pantry",        3, false),
        ("Drinks/Supps",  4, false),
        ("Bag",           5, true)
    };

    private async Task SeedAsync()
    {
        var db = _connection!;

        if (await db.Table<Category>().CountAsync() == 0)
        {
            var now = DateTime.UtcNow;
            var categories = DefaultCategories.Select(c => new Category
            {
                Name = c.Name,
                SortOrder = c.SortOrder,
                IsSystem = c.IsSystem,
                ColourHex = "#0072CE",
                CreatedUtc = now
            });
            await db.InsertAllAsync(categories);
        }

        if (await db.Table<FoodItem>().CountAsync() == 0)
        {
            await db.InsertAllAsync(SampleFoods());
        }

        if (await db.Table<Recipe>().CountAsync() == 0)
        {
            await SeedDemoRecipeAsync();
        }
    }

    /// <summary>
    /// The nine Coles products, with figures taken from typical published values for
    /// these lines. Treat the numbers as a starting point and correct them against the
    /// actual panel on the pack before relying on them.
    /// </summary>
    private static IEnumerable<FoodItem> SampleFoods()
    {
        var now = DateTime.UtcNow;

        FoodItem Make(
            string name, string brand,
            double kj, double protein, double fat, double satFat,
            double carbs, double sugar, double sodium,
            double serving, double cookFactor, bool ml)
            => new()
            {
                Name = name,
                Brand = brand,
                EnergyKj = kj,
                ProteinGrams = protein,
                FatTotalGrams = fat,
                FatSaturatedGrams = satFat,
                CarbsTotalGrams = carbs,
                SugarsGrams = sugar,
                DietaryFibreGrams = 0,
                SodiumMg = sodium,
                UsesMillilitres = ml,
                DefaultServingGrams = serving,
                LastConsumedGrams = serving,
                LastConsumedQuantity = 1,
                CookedFactor = cookFactor,
                Basis = NutritionBasis.Per100gAsSold,
                CreatedUtc = now,
                LastUsedUtc = now
            };

        yield return Make("Stonebaked White Sourdough Vienna", "Coles Bakery",
            1030, 9.0, 2.0, 0.4, 45.0, 1.5, 480, 100, 1.0, false);

        yield return Make("Mayonnaise", "Kewpie",
            2900, 1.5, 76.0, 12.0, 4.0, 3.0, 700, 15, 1.0, false);

        yield return Make("Finest Mashing Potatoes", "Coles",
            305, 2.0, 0.1, 0.0, 15.0, 0.5, 8, 150, 1.0, false);

        yield return Make("Farm to Pot Organic Yoghurt Greek Style", "Jalna",
            560, 9.2, 6.5, 4.3, 5.5, 5.5, 60, 100, 1.0, false);

        yield return Make("Hass Avocados", "Coles",
            700, 2.0, 15.0, 2.1, 3.4, 0.5, 7, 150, 1.0, false);

        yield return Make("Low Fat Cottage Cheese Original", "Bulla Dairy",
            385, 12.0, 2.0, 1.4, 3.5, 3.5, 340, 100, 1.0, false);

        yield return Make("Original Liquid Seasoning", "Maggi",
            480, 6.0, 0.0, 0.0, 12.0, 6.0, 5200, 5, 1.0, true);

        yield return Make("Stand 'n Stuff Taco Shells", "Old El Paso",
            2010, 7.0, 20.0, 9.0, 60.0, 1.0, 400, 32, 1.0, false);

        yield return Make("Sauerkraut", "Sandhurst",
            105, 1.0, 0.0, 0.0, 4.0, 1.0, 700, 50, 1.0, false);
    }
}