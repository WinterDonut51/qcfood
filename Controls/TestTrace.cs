namespace QCFood.Controls;

/// <summary>
/// For the test scripts only (tools\step1-check.ps1): writes one log line per control that
/// has a test label (AutomationId), with the centre of the control on the screen in pixels:
///   QCFOOD at D1.n644 540 470
/// The script reads these with adb logcat and taps the real position, so a test works on
/// any screen and any data (Rev164: fixed tap points failed on the phone, whose bigger
/// figures wrap the nutrient block to three lines). Nothing changes on screen.
/// </summary>
public static class TestTrace
{
    /// <summary>Logs every labelled control under <paramref name="root"/> shortly after layout.</summary>
    public static void Positions(Element root, int delayMs = 450)
    {
        if (root.Dispatcher is not { } d) return;
        d.DispatchDelayed(TimeSpan.FromMilliseconds(delayMs), () =>
        {
            try
            {
                Console.WriteLine("QCFOOD positions begin");
                Walk(root);
                Console.WriteLine("QCFOOD positions end");
            }
            catch { }
        });
    }

    /// <summary>
    /// Step 2: called when a page appears. Logs "QCFOOD page &lt;name&gt;" and then the
    /// positions, so a test knows which screen it is on.
    /// </summary>
    public static void Page(ContentPage page, string name)
    {
        Console.WriteLine($"QCFOOD page {name}");
        Positions(page, 700);
    }

    private static void Walk(Element e)
    {
        if (e is VisualElement { IsVisible: false }) return;
        if (e is View v)
        {
            if (!string.IsNullOrEmpty(v.AutomationId)) Log(v);
            Wide(v);
        }
        foreach (var child in ((IElementController)e).LogicalChildren) Walk(child);
    }

    private static void Log(View v)
    {
#if ANDROID
        if (v.Handler?.PlatformView is not Android.Views.View pv || pv.Width == 0 || !pv.IsShown) return;
        var at = new int[2];
        pv.GetLocationOnScreen(at);
        Console.WriteLine($"QCFOOD at {v.AutomationId} {at[0] + pv.Width / 2} {at[1] + pv.Height / 2}");
#endif
    }

    /// <summary>
    /// "No sideways scrolling" check: logs any shown view that sticks out past the
    /// left or right screen edge ("QCFOOD wide &lt;id or type&gt; left right"). Views
    /// inside a sheet that is sliding are skipped by the caller's delay.
    /// </summary>
    private static void Wide(View v)
    {
#if ANDROID
        if (v.Handler?.PlatformView is not Android.Views.View pv || pv.Width == 0 || !pv.IsShown) return;
        var screen = pv.Resources?.DisplayMetrics?.WidthPixels ?? 0;
        if (screen <= 0) return;
        var at = new int[2];
        pv.GetLocationOnScreen(at);
        if (at[0] < -2 || at[0] + pv.Width > screen + 2)
        {
            var id = string.IsNullOrEmpty(v.AutomationId) ? v.GetType().Name : v.AutomationId;
            Console.WriteLine($"QCFOOD wide {id} {at[0]} {at[0] + pv.Width}");
        }
#endif
    }
}
