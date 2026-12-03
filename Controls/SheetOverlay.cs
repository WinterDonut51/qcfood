namespace QCFood.Controls;

/// <summary>
/// Every pop-up is a bottom sheet (PLAN.txt 1.4): white, 24 dp top corners, grab handle,
/// page behind dimmed. Closes four ways: its own X, a tap on the dim area, a swipe down
/// on the sheet, and phone Back (the page's OnBackButtonPressed). Pages register how to
/// close a sheet with <see cref="OnDismiss"/> so dim tap and swipe run the same code as X.
/// Every show and hide is numbered, so a HideNow while ShowAsync is still running no
/// longer leaves a half-faded sheet behind (defect 8). Styling: SheetOverlay.Prepare.cs.
/// </summary>
public static partial class SheetOverlay
{
    private const uint FadeInMs = 220;
    private const uint FadeOutMs = 160;

    private static readonly Dictionary<View, Func<Task>> Dismissers = new();
    private static readonly Dictionary<View, int> Generation = new();

    /// <summary>The code that closes this sheet (resets page state). Used by dim tap and swipe.</summary>
    public static void OnDismiss(View overlay, Func<Task> close) => Dismissers[overlay] = close;

    private static int Next(View overlay)
    {
        var g = Generation.TryGetValue(overlay, out var n) ? n + 1 : 1;
        Generation[overlay] = g;
        return g;
    }

    private static bool Current(View overlay, int g) =>
        Generation.TryGetValue(overlay, out var n) && n == g;

    public static async Task ShowAsync(View overlay, View? card = null, double slideFrom = 0)
    {
        var g = Next(overlay);
        if (card is Border border) Prepare(overlay, border);

        overlay.Opacity = 0;
        overlay.IsVisible = true;

        if (card is not null) card.TranslationY = Math.Max(slideFrom, 600);

        Task fade = overlay.FadeToAsync(1, FadeInMs, Easing.CubicOut);
        Task slide = card is not null ? card.TranslateToAsync(0, 0, FadeInMs, Easing.CubicOut) : Task.CompletedTask;
        await Task.WhenAll(fade, slide);

        if (!Current(overlay, g)) return;
        overlay.Opacity = 1;
        if (card is not null) card.TranslationY = 0;
        Trace(overlay, card, "open");
        TestTrace.Positions(overlay, 150);
    }

    // One line per open / close for the test scripts (adb logcat | QCFOOD).
    private static void Trace(View overlay, View? card, string what)
    {
        var id = !string.IsNullOrEmpty(card?.AutomationId) ? card!.AutomationId
            : !string.IsNullOrEmpty(overlay.AutomationId) ? overlay.AutomationId
            : card?.StyleId ?? overlay.GetType().Name;
        Console.WriteLine($"QCFOOD sheet {what} {id}");
    }

    public static async Task HideAsync(View overlay, View? card = null, double slideTo = 0)
    {
        var g = Next(overlay);
        Task fade = overlay.FadeToAsync(0, FadeOutMs, Easing.CubicIn);
        Task slide = card is not null
            ? card.TranslateToAsync(0, Math.Max(slideTo, card.Height > 0 ? card.Height : 600), FadeOutMs, Easing.CubicIn)
            : Task.CompletedTask;
        await Task.WhenAll(fade, slide);

        if (!Current(overlay, g)) return;
        overlay.IsVisible = false;
        overlay.Opacity = 1;
        if (card is not null) card.TranslationY = 0;
        Trace(overlay, card, "closed");
        if (overlay.Parent is Element page) TestTrace.Positions(Root(page), 150);
    }

    private static Element Root(Element e)
    {
        while (e.Parent is Element p && e is not Page) e = p;
        return e;
    }

    /// <summary>Hides a sheet immediately, for the back button and page resets.</summary>
    public static void HideNow(View overlay)
    {
        Next(overlay);
        overlay.AbortAnimation("FadeTo");
        overlay.IsVisible = false;
        overlay.Opacity = 1;
        Trace(overlay, null, "closed-now");
        if (overlay.Parent is Element page) TestTrace.Positions(Root(page), 150);
    }

    private static Task Dismiss(View overlay, View card) =>
        Dismissers.TryGetValue(overlay, out var close) ? close() : HideAsync(overlay, card);
}
