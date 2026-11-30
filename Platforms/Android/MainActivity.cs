using Android.App;
using Android.Graphics;
using Android.Content.PM;
using Android.OS;

namespace QCFood
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ScreenOrientation = ScreenOrientation.Portrait, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {

    protected override void OnCreate(Android.OS.Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // Black system bars with light icons, so the clock, battery and
        // notification icons stay readable above every page.
        try
        {
            if (Window is not null)
            {
                Window.SetStatusBarColor(Android.Graphics.Color.White);
                Window.SetNavigationBarColor(Android.Graphics.Color.Black);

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
