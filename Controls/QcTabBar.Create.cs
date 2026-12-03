using QCFood.Resources.Styles;

namespace QCFood.Controls;

// The Create (+) button (PLAN.txt 1.6): one solid colour at a time, dissolving
// amber -> orange -> pink -> main -> indigo and back (ping-pong), about 1.5 s per
// colour, with a heartbeat to about 106 % once a second. No glow. Stops when the
// bar leaves the screen and when Android "Remove animations" is on.
public sealed partial class QcTabBar
{
    private static readonly Color[] FadeStops =
    {
        Color.FromArgb("#E8A317"), Color.FromArgb("#FA7E1E"), Color.FromArgb("#D62976"),
        QcPalette.Accent, Color.FromArgb("#4F5BD5")
    };

    private const uint StepMs = 1500;

    private bool _animating;
    private bool _onScreen;
    private bool _pressed;

    private static bool _appRunning = true;
    private static event Action? AppStateChanged;

    /// <summary>Called by App when the window goes to the background or comes back.</summary>
    public static void SetAppRunning(bool running)
    {
        if (_appRunning == running) return;
        _appRunning = running;
        Console.WriteLine($"QCFOOD create-fade app-running={running}"); // read by the test (adb logcat)
        AppStateChanged?.Invoke();
    }

    /// <summary>Runs the + only while its bar is on screen, the app is in front and it is not pressed.</summary>
    private void UpdateAnimation()
    {
        if (_onScreen && _appRunning && !_pressed) StartAnimation();
        else StopAnimation();
    }

    private void WireAnimation()
    {
        Loaded += (_, _) => { _onScreen = true; UpdateAnimation(); };
        Unloaded += (_, _) => { _onScreen = false; UpdateAnimation(); };
        AppStateChanged += () => MainThread.BeginInvokeOnMainThread(UpdateAnimation);

        // The + stops while a finger is on it (PLAN 1.6).
        var pointer = new PointerGestureRecognizer();
        pointer.PointerPressed += (_, _) => { _pressed = true; UpdateAnimation(); };
        pointer.PointerReleased += (_, _) => { _pressed = false; UpdateAnimation(); };
        pointer.PointerExited += (_, _) => { if (_pressed) { _pressed = false; UpdateAnimation(); } };
        _create.GestureRecognizers.Add(pointer);
    }

    /// <summary>Exposed for the test system: the + colour right now.</summary>
    public Color CreateColour => _create.BackgroundColor;

    internal static bool AnimationsOff()
    {
#if ANDROID
        try
        {
            var ctx = Android.App.Application.Context;
            var scale = Android.Provider.Settings.Global.GetFloat(ctx.ContentResolver,
                Android.Provider.Settings.Global.AnimatorDurationScale, 1f);
            return scale == 0f;
        }
        catch { return false; }
#else
        return false;
#endif
    }

    private void StartAnimation()
    {
        if (_animating || AnimationsOff()) return;
        _animating = true;

        var sequence = new List<Color>(FadeStops);
        for (var i = FadeStops.Length - 2; i >= 1; i--) sequence.Add(FadeStops[i]);
        var steps = sequence.Count;

        var fade = new Animation(t =>
        {
            var pos = t * steps;
            var i = (int)Math.Floor(pos) % steps;
            var f = (float)(pos - Math.Floor(pos));
            var a = sequence[i];
            var b = sequence[(i + 1) % steps];
            _create.BackgroundColor = new Color(
                a.Red + (b.Red - a.Red) * f,
                a.Green + (b.Green - a.Green) * f,
                a.Blue + (b.Blue - a.Blue) * f);
        });
        fade.Commit(_create, "qc-fade", 32, (uint)(StepMs * steps), Easing.Linear, repeat: () => _animating);

        var beat = new Animation
        {
            { 0, 0.3, new Animation(v => _create.Scale = v, 1, 1.06, Easing.CubicOut) },
            { 0.3, 0.6, new Animation(v => _create.Scale = v, 1.06, 0.98, Easing.CubicInOut) },
            { 0.6, 1, new Animation(v => _create.Scale = v, 0.98, 1, Easing.CubicIn) }
        };
        beat.Commit(_create, "qc-beat", 32, 1000, Easing.Linear, repeat: () => _animating);
    }

    private void StopAnimation()
    {
        _animating = false;
        _create.AbortAnimation("qc-fade");
        _create.AbortAnimation("qc-beat");
        _create.Scale = 1;
    }

    /// <summary>Pauses the + while the app is in the background.</summary>
    public void SetRunning(bool running)
    {
        if (running) StartAnimation(); else StopAnimation();
    }
}
