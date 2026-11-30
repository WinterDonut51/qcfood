using QCFood.Models;

namespace QCFood.Services;

public sealed class AppSettings
{
    public static AppSettings Instance { get; } = new();

    private const string KeyEnergy = "qc_target_energy_kj";
    private const string KeyProtein = "qc_target_protein_g";
    private const string KeyFat = "qc_target_fat_g";
    private const string KeyCarbs = "qc_target_carbs_g";

    private const string KeyWeekStart = "qc_week_start";
    private const string KeyBreakfastEnd = "qc_meal_breakfast_end";
    private const string KeyLunchEnd = "qc_meal_lunch_end";
    private const string KeyDinnerEnd = "qc_meal_dinner_end";

    private const string KeyAiProvider = "qc_ai_provider";
    private const string KeyAiModel = "qc_ai_model";
    private const string KeyAssistantIdle = "qc_assistant_idle_minutes";
    private const string KeyNudges = "qc_nudges_enabled";
    private const string KeyIconStyle = "qc_icon_style";
    private const string KeyAllowRotation = "qc_allow_rotation";

    private const string SecureAiKey = "qc_ai_api_key";

    // ---------- Daily targets ----------

    public double EnergyTargetKj
    {
        get => Preferences.Default.Get(KeyEnergy, 0d);
        set => Preferences.Default.Set(KeyEnergy, value);
    }

    public double ProteinTargetG
    {
        get => Preferences.Default.Get(KeyProtein, 0d);
        set => Preferences.Default.Set(KeyProtein, value);
    }

    public double FatTargetG
    {
        get => Preferences.Default.Get(KeyFat, 0d);
        set => Preferences.Default.Set(KeyFat, value);
    }

    public double CarbsTargetG
    {
        get => Preferences.Default.Get(KeyCarbs, 0d);
        set => Preferences.Default.Set(KeyCarbs, value);
    }

    public bool HasEnergyTarget => EnergyTargetKj > 0;
    public bool HasProteinTarget => ProteinTargetG > 0;
    public bool HasFatTarget => FatTargetG > 0;
    public bool HasCarbsTarget => CarbsTargetG > 0;

    // ---------- Appearance ----------

    /// <summary>1 to 5. Chooses which pencil icon the library uses.</summary>
    public int IconStyle
    {
        get => Preferences.Default.Get(KeyIconStyle, 1);
        set => Preferences.Default.Set(KeyIconStyle, Math.Clamp(value, 1, 5));
    }

    public string PencilIcon => "pencil.png";

    /// <summary>
    /// Off by default. When off the app stays portrait and ignores the phone's
    /// auto-rotate setting; when on it follows the phone.
    /// </summary>
    public bool AllowRotation
    {
        get => Preferences.Default.Get(KeyAllowRotation, false);
        set => Preferences.Default.Set(KeyAllowRotation, value);
    }

    // ---------- Calendar ----------

    public DayOfWeek WeekStart
    {
        get => (DayOfWeek)Preferences.Default.Get(KeyWeekStart, (int)DayOfWeek.Monday);
        set => Preferences.Default.Set(KeyWeekStart, (int)value);
    }

    // ---------- Meal windows ----------

    public TimeSpan BreakfastEnd
    {
        get => TimeSpan.FromTicks(Preferences.Default.Get(
            KeyBreakfastEnd, new TimeSpan(9, 59, 0).Ticks));
        set => Preferences.Default.Set(KeyBreakfastEnd, value.Ticks);
    }

    public TimeSpan LunchEnd
    {
        get => TimeSpan.FromTicks(Preferences.Default.Get(
            KeyLunchEnd, new TimeSpan(14, 29, 0).Ticks));
        set => Preferences.Default.Set(KeyLunchEnd, value.Ticks);
    }

    public TimeSpan DinnerEnd
    {
        get => TimeSpan.FromTicks(Preferences.Default.Get(
            KeyDinnerEnd, new TimeSpan(23, 59, 0).Ticks));
        set => Preferences.Default.Set(KeyDinnerEnd, value.Ticks);
    }

    public MealCategory MealFor(DateTime when)
    {
        var time = when.TimeOfDay;

        if (time < BreakfastEnd) return MealCategory.Breakfast;
        if (time < LunchEnd) return MealCategory.Lunch;

        return MealCategory.Dinner;
    }

    // ---------- Assistant & AI ----------

    public int AssistantIdleMinutes
    {
        get => Preferences.Default.Get(KeyAssistantIdle, 5);
        set => Preferences.Default.Set(KeyAssistantIdle, value);
    }

    public bool MissedMealNudgesEnabled
    {
        get => Preferences.Default.Get(KeyNudges, true);
        set => Preferences.Default.Set(KeyNudges, value);
    }

    public string AiProvider
    {
        get => Preferences.Default.Get(KeyAiProvider, "Google Gemini");
        set => Preferences.Default.Set(KeyAiProvider, value);
    }

    public string AiModel
    {
        get => Preferences.Default.Get(KeyAiModel, "gemini-3.8-flash");
        set => Preferences.Default.Set(KeyAiModel, value);
    }

    public Task<string?> GetAiKeyAsync() => SecureStorage.Default.GetAsync(SecureAiKey);

    public async Task SetAiKeyAsync(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            SecureStorage.Default.Remove(SecureAiKey);
            return;
        }

        await SecureStorage.Default.SetAsync(SecureAiKey, key.Trim());
    }

    public async Task<bool> HasAiKeyAsync() =>
        !string.IsNullOrWhiteSpace(await GetAiKeyAsync());
}