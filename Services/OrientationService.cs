namespace QCFood.Services;

/// <summary>
/// Applies the in-app rotation preference. The app never touches the phone's
/// auto-rotate switch; it only decides whether it honours it.
/// </summary>
public static class OrientationService
{
    public static void Apply()
    {
        var allow = AppSettings.Instance.AllowRotation;

#if ANDROID
        var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
        if (activity is null) return;

        activity.RequestedOrientation = allow
            ? Android.Content.PM.ScreenOrientation.Unspecified
            : Android.Content.PM.ScreenOrientation.Portrait;
#endif
    }
}
