namespace QCFood.Controls;

/// <summary>
/// The shared look for every floating sheet: the page behind is tinted and the
/// sheet fades in over it. Keeps the calendar, the edit sheet and the library
/// sheets behaving the same way.
/// </summary>
public static class SheetOverlay
{
    private const uint FadeInMs = 170;
    private const uint FadeOutMs = 130;

    /// <summary>
    /// Shows <paramref name="overlay"/> and fades it in. When <paramref name="card"/>
    /// and <paramref name="slideFrom"/> are given the card also slides up into place.
    /// </summary>
    public static async Task ShowAsync(View overlay, View? card = null, double slideFrom = 0)
    {
        var slides = card is not null && slideFrom != 0;

        overlay.Opacity = 0;
        overlay.IsVisible = true;

        if (slides) card!.TranslationY = slideFrom;

        Task fade = overlay.FadeToAsync(1, FadeInMs, Easing.CubicOut);
        Task slide = slides
            ? card!.TranslateToAsync(0, 0, FadeInMs, Easing.CubicOut)
            : Task.CompletedTask;

        await Task.WhenAll(fade, slide);
    }

    /// <summary>Fades <paramref name="overlay"/> out.</summary>
    public static async Task HideAsync(View overlay, View? card = null, double slideTo = 0)
    {
        var slides = card is not null && slideTo != 0;

        Task fade = overlay.FadeToAsync(0, FadeOutMs, Easing.CubicIn);
        Task slide = slides
            ? card!.TranslateToAsync(0, slideTo, FadeOutMs, Easing.CubicIn)
            : Task.CompletedTask;

        await Task.WhenAll(fade, slide);

        overlay.IsVisible = false;
        overlay.Opacity = 1;
    }

    /// <summary>Hides a sheet immediately, for the back button and page resets.</summary>
    public static void HideNow(View overlay)
    {
        overlay.IsVisible = false;
        overlay.Opacity = 1;
    }
}
