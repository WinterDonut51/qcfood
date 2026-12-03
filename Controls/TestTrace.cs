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

    private static void Walk(Element e)
    {
        if (e is VisualElement { IsVisible: false }) return;
        if (e is View v && !string.IsNullOrEmpty(v.AutomationId)) Log(v);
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
}
