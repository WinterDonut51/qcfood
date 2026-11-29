namespace QCFood.Controls;

/// <summary>
/// Applies a Gaussian blur to a view on Android via RenderEffect.
/// Android 12+ only; failures are swallowed because blur is cosmetic.
/// </summary>
public static class BlurBackdrop
{
    /// <summary>Soft enough to lift the card, light enough to keep the page legible.</summary>
    private const float DefaultRadius = 5.5f;

    public static void Set(Microsoft.Maui.Controls.View? view, bool enabled, float radius = DefaultRadius)
    {
#if ANDROID
        if (view?.Handler?.PlatformView is not Android.Views.View native) return;
        if (!OperatingSystem.IsAndroidVersionAtLeast(31)) return;

        try
        {
            if (enabled)
            {
                native.SetRenderEffect(
                    Android.Graphics.RenderEffect.CreateBlurEffect(
                        radius, radius, Android.Graphics.Shader.TileMode.Clamp));
            }
            else
            {
                native.SetRenderEffect(null);
            }
        }
        catch
        {
        }
#else
        _ = view;
        _ = enabled;
        _ = radius;
#endif
    }
}