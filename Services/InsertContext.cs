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

    /// <summary>
    /// The day the add was started from. Null means today. A past day's plus
    /// button logs to that day, not to now.
    /// </summary>
    public static DateTime? Date { get; private set; }

    /// <summary>Message for Entry to show once, after a single-entry add.</summary>
    private static string? _pendingToast;

    public static void Set(MealCategory meal, DateTime? date = null)
    {
        Meal = meal;
        Date = date?.Date;
    }

    public static void Clear()
    {
        Meal = null;
        Date = null;
    }

    public static void SetToast(string message) => _pendingToast = message;

    public static string? TakeToast()
    {
        var message = _pendingToast;
        _pendingToast = null;
        return message;
    }
}

/// <summary>
/// Carries a one-off request to open the Library add sheet for a specific food,
/// pre-filled from an existing entry. Used by the copy button on a past day.
/// Read once, then cleared.
/// </summary>
public static class CopyRequest
{
    public sealed record Request(
        int FoodItemId,
        double Amount,
        double Quantity,
        bool MeasuredInMl,
        bool IsCooked,
        MealCategory Meal,
        DateTime ReturnTo);

    public static Request? Pending { get; private set; }

    public static void Set(Request request) => Pending = request;

    public static Request? Take()
    {
        var pending = Pending;
        Pending = null;
        return pending;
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