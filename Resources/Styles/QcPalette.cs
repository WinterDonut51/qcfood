namespace QCFood.Resources.Styles;

/// <summary>
/// The app's colours in one place. Pages and drawables used to declare their own
/// private copies of these hex values, which is how a palette drifts.
/// Mirrors Resources/Styles/QcTheme.xaml; both must change together.
/// </summary>
public static class QcPalette
{
    public const string AccentHex = "#0072CE";
    public const string InkHex = "#15202B";
    public const string MutedHex = "#5C6B7A";
    public const string StrokeHex = "#E2E8F0";
    public const string TintHex = "#E7F1FB";
    public const string GoodHex = "#12B76A";
    public const string DangerHex = "#D32F2F";
    public const string DisabledHex = "#C3CDD8";
    public const string TrackHex = "#EAEFF5";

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