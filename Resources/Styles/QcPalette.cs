namespace QCFood.Resources.Styles;

/// <summary>
/// The app's colours in one place. Pages and drawables used to declare their own
/// private copies of these hex values, which is how a palette drifts.
/// Mirrors Resources/Styles/QcTheme.xaml; both must change together.
/// </summary>
public static class QcPalette
{
    public const string AccentHex = "#6D4AFF";
    public const string InkHex = "#1C1C1E";
    public const string MutedHex = "#737373";
    public const string StrokeHex = "#E6E6E6";
    public const string TintHex = "#F0EBFF";
    public const string GoodHex = "#12B76A";
    public const string DangerHex = "#E5484D";
    public const string DisabledHex = "#C3CDD8";
    public const string TrackHex = "#EFEFEF";

    public static readonly Color Accent = Color.FromArgb(AccentHex);
    public static readonly Color Ink = Color.FromArgb(InkHex);
    public static readonly Color Muted = Color.FromArgb(MutedHex);
    public static readonly Color Stroke = Color.FromArgb(StrokeHex);
    public static readonly Color Tint = Color.FromArgb(TintHex);
    public static readonly Color Good = Color.FromArgb(GoodHex);
    public static readonly Color Danger = Color.FromArgb(DangerHex);
    public static readonly Color Disabled = Color.FromArgb(DisabledHex);
    public static readonly Color Track = Color.FromArgb(TrackHex);
}