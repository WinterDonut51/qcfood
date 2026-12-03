using Android.App;
using Android.Graphics;
using Android.Content.PM;
using Android.OS;

namespace QCFood
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {

    private float _downX, _downY;
    private long _downTime;

    // Sees every touch before any view (the CollectionView would take it), and reports a
    // quick, clearly sideways swipe to QCFood.Controls.PageSwipe. The touch still goes on.
    public override bool DispatchTouchEvent(Android.Views.MotionEvent? e)
    {
        if (e is not null)
        {
            if (e.ActionMasked == Android.Views.MotionEventActions.Down)
            {
                _downX = e.RawX; _downY = e.RawY; _downTime = e.EventTime;
            }
            else if (e.ActionMasked == Android.Views.MotionEventActions.Up)
            {
                var density = Resources?.DisplayMetrics?.Density ?? 3f;
                var dx = (e.RawX - _downX) / density;
                var dy = (e.RawY - _downY) / density;
                if (Math.Abs(dx) > 80 && Math.Abs(dx) > 2 * Math.Abs(dy) && e.EventTime - _downTime < 700)
                    QCFood.Controls.PageSwipe.Raise(dx < 0 ? 1 : -1);
            }
        }
        return base.DispatchTouchEvent(e);
    }

    protected override void OnCreate(Android.OS.Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // Status bar white with dark icons, navigation bar black with light
        // icons, so the clock and battery stay readable above every page.
        // SetStatusBarColor and SetNavigationBarColor are deprecated from
        // Android 35, where the system draws them from the theme instead and
        // ignores these calls. Kept for API 34 and below, so the warning is
        // suppressed here rather than silencing it project-wide.
        try
        {
            if (Window is not null)
            {
#pragma warning disable CA1422 // deprecated on Android 35+, intentional for 34 and below
                Window.SetStatusBarColor(Android.Graphics.Color.White);
                Window.SetNavigationBarColor(Android.Graphics.Color.Black);
#pragma warning restore CA1422

                if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.R)
                {
                    var controller = Window.InsetsController;
                    if (controller is not null) controller.SetSystemBarsAppearance(8, 8);
                }
            }
        }
        catch
        {
        }
    }
}
}
