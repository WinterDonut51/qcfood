using QCFood.Models;

namespace QCFood.Services;

/// <summary>
/// Carries "which meal am I adding to" across a tab switch. Adding is a single-entry
/// operation: the Library returns to Entry as soon as something is logged, so the
/// user never sees a banner or a Done button.
/// </summary>
public static class InsertContext
{
    public static MealCategory? Meal { get; private set; }

    /// <summary>Message for Entry to show once, after a single-entry add.</summary>
    private static string? _pendingToast;

    public static void Set(MealCategory meal) => Meal = meal;

    public static void Clear() => Meal = null;

    public static void SetToast(string message) => _pendingToast = message;

    public static string? TakeToast()
    {
        var message = _pendingToast;
        _pendingToast = null;
        return message;
    }
}

/// <summary>
/// Carries "which day should Entry open on" from a history or calendar tap.
/// Read once, then cleared.
/// </summary>
public static class DateContext
{
    public static DateTime? PendingDate { get; private set; }

    public static void Set(DateTime date) => PendingDate = date.Date;

    public static DateTime? Take()
    {
        var pending = PendingDate;
        PendingDate = null;
        return pending;
    }
}