using QCFood.Resources.Styles;
using QCFood.Services;

namespace QCFood.Controls;

/// <summary>
/// Draws one food icon from FoodIcons on a canvas, scaled from its 24 x 24 grid, so it is
/// sharp and never clipped at any size. Two layers: the body (the inside, filled when
/// <see cref="Filled"/> is set - used later for "verified") and the detail lines on top.
/// No icon draws a plain grey plate.
/// </summary>
public sealed class FoodIconView : GraphicsView
{
    private readonly IconDrawable _drawable = new();

    /// <summary>XAML needs a constructor with no arguments; the size defaults to 32.</summary>
    public FoodIconView() : this(32) { }

    public FoodIconView(double size)
    {
        Drawable = _drawable;
        InputTransparent = true;
        BackgroundColor = Colors.Transparent;
        Size = size;
    }

    /// <summary>Drawn size in device-independent units.</summary>
    public double Size
    {
        get => WidthRequest;
        set { WidthRequest = value; HeightRequest = value; }
    }

    /// <summary>Bindable so a list template can set the icon; same as calling Show(icon).</summary>
    public static readonly BindableProperty IconProperty = BindableProperty.Create(
        nameof(Icon), typeof(FoodIcon), typeof(FoodIconView), null,
        propertyChanged: (b, _, n) => ((FoodIconView)b).Paint(n as FoodIcon, ((FoodIconView)b).Filled));

    public FoodIcon? Icon
    {
        get => (FoodIcon?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public bool Filled => _drawable.Filled;

    public void Show(FoodIcon? icon, bool filled = false)
    {
        _drawable.Filled = filled;
        if (ReferenceEquals(Icon, icon)) Paint(icon, filled);
        else Icon = icon;   // the property handler paints
    }

    private void Paint(FoodIcon? icon, bool filled)
    {
        _drawable.Icon = icon;
        _drawable.Filled = filled;
        Invalidate();
    }

    private sealed class IconDrawable : IDrawable
    {
        private const string PlateBody = "M 4 12 A 8 8 0 1 0 20 12 A 8 8 0 1 0 4 12 Z";
        private const string PlateDetail = "M 7 12 A 5 5 0 1 0 17 12 A 5 5 0 1 0 7 12 Z";

        private static readonly Dictionary<string, PathF?> Cache = new();

        public FoodIcon? Icon { get; set; }
        public bool Filled { get; set; }

        public void Draw(ICanvas canvas, RectF rect)
        {
            var side = Math.Min(rect.Width, rect.Height);
            if (side <= 0) return;

            canvas.SaveState();
            canvas.Translate(rect.X + (rect.Width - side) / 2, rect.Y + (rect.Height - side) / 2);
            canvas.Scale(side / 24f, side / 24f);

            canvas.StrokeColor = Icon is null ? QcPalette.Disabled : QcPalette.Ink;
            canvas.StrokeSize = 1.7f;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeLineJoin = LineJoin.Round;

            var body = Parse(Icon?.Body ?? PlateBody);
            var detail = Parse(Icon?.Detail ?? PlateDetail);

            if (body is not null)
            {
                if (Filled)
                {
                    canvas.FillColor = QcPalette.Good;
                    canvas.FillPath(body);
                }
                canvas.DrawPath(body);
            }

            if (detail is not null) canvas.DrawPath(detail);

            canvas.RestoreState();
        }

        private static PathF? Parse(string data)
        {
            if (string.IsNullOrWhiteSpace(data)) return null;
            if (Cache.TryGetValue(data, out var cached)) return cached;

            PathF? path;
            try
            {
                path = PathBuilder.Build(data);
            }
            catch (Exception)
            {
                // A malformed icon draws nothing rather than taking the page down.
                path = null;
            }

            Cache[data] = path;
            return path;
        }
    }
}
