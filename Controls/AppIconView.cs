using QCFood.Resources.Styles;

namespace QCFood.Controls;

/// <summary>One app icon: number, name, path data, optional fixed colour, and whether it is solid.</summary>
public sealed record AppIcon(int Id, string Name, string Data, string? FixedColour, bool Solid);

public static partial class AppIcons
{
    private static Dictionary<int, AppIcon>? _byId;

    public static AppIcon? Find(int id)
    {
        _byId ??= All.ToDictionary(i => i.Id);
        return _byId.TryGetValue(id, out var icon) ? icon : null;
    }

    // Numbers used across the app (PLAN.txt 3.1), named so the code reads plainly.
    public const int Today = 601, Library = 602, Create = 603, History = 604, Profile = 605;
    public const int Back = 606, Close = 607, ChevronLeft = 608, ChevronRight = 609, ChevronDown = 610;
    public const int Search = 612, Add = 613, Minus = 614, Edit = 615, Delete = 616, Undo = 617, Done = 618;
    public const int CopyToToday = 619, Calendar = 620, Sort = 621, Label = 622, Reset = 623, ShareIn = 624;
    public const int Ingredient = 625, Recipe = 626, LogFood = 627, Breakfast = 628, Lunch = 629, Dinner = 630;
    public const int Raw = 631, Cooked = 632, Weight = 633, Serves = 634, NutritionLabel = 635, Rating = 636;
    public const int Camera = 637, Gallery = 638, Link = 639, Website = 640, Video = 641;
    public const int Energy = 642, Protein = 643, Fat = 644, Carbs = 645, Target = 646, Average = 647;
    public const int MealWindows = 652, Settings = 653, Data = 654, Info = 655, Snacks = 657;
}

/// <summary>
/// Draws one app icon (AppIcons) scaled from its 24 x 24 grid with round 1.8 dp strokes.
/// The colour is the icon's fixed colour (the nutrient icons) unless <see cref="Colour"/> is set.
/// </summary>
public sealed class AppIconView : GraphicsView
{
    private readonly IconDrawable _drawable = new();

    public AppIconView() : this(AppIcons.Add, 22) { }

    public AppIconView(int icon, double size = 22, Color? colour = null)
    {
        Drawable = _drawable;
        InputTransparent = true;
        BackgroundColor = Colors.Transparent;
        WidthRequest = size;
        HeightRequest = size;
        Icon = icon;
        if (colour is not null) Colour = colour;
    }

    public static readonly BindableProperty IconProperty = BindableProperty.Create(
        nameof(Icon), typeof(int), typeof(AppIconView), 0,
        propertyChanged: (b, _, n) => ((AppIconView)b).Repaint());

    public static readonly BindableProperty ColourProperty = BindableProperty.Create(
        nameof(Colour), typeof(Color), typeof(AppIconView), null,
        propertyChanged: (b, _, n) => ((AppIconView)b).Repaint());

    public static readonly BindableProperty StrokeProperty = BindableProperty.Create(
        nameof(Stroke), typeof(double), typeof(AppIconView), 1.8,
        propertyChanged: (b, _, n) => ((AppIconView)b).Repaint());

    public static readonly BindableProperty SizeProperty = BindableProperty.Create(
        nameof(Size), typeof(double), typeof(AppIconView), 22.0,
        propertyChanged: (b, _, n) => { var v = (AppIconView)b; v.WidthRequest = (double)n; v.HeightRequest = (double)n; });

    public int Icon { get => (int)GetValue(IconProperty); set => SetValue(IconProperty, value); }

    public Color? Colour { get => (Color?)GetValue(ColourProperty); set => SetValue(ColourProperty, value); }

    public double Stroke { get => (double)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }

    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    /// <summary>Fills the shape as well as stroking it (the active tab icons).</summary>
    public bool Fill { get => _drawable.Fill; set { _drawable.Fill = value; Invalidate(); } }

    private void Repaint()
    {
        var icon = AppIcons.Find(Icon);
        _drawable.Icon = icon;
        _drawable.Colour = Colour ?? (icon?.FixedColour is { } hex ? Color.FromArgb(hex) : QcPalette.Ink);
        _drawable.Stroke = (float)Stroke;
        Invalidate();
    }

    private sealed class IconDrawable : IDrawable
    {
        private static readonly Dictionary<string, PathF?> Cache = new();

        public AppIcon? Icon { get; set; }
        public Color Colour { get; set; } = QcPalette.Ink;
        public float Stroke { get; set; } = 1.8f;
        public bool Fill { get; set; }

        public void Draw(ICanvas canvas, RectF rect)
        {
            if (Icon is null) return;
            var side = Math.Min(rect.Width, rect.Height);
            if (side <= 0) return;

            var path = Parse(Icon.Data);
            if (path is null) return;

            canvas.SaveState();
            canvas.Translate(rect.X + (rect.Width - side) / 2, rect.Y + (rect.Height - side) / 2);
            canvas.Scale(side / 24f, side / 24f);

            canvas.StrokeColor = Colour;
            canvas.StrokeSize = Stroke;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeLineJoin = LineJoin.Round;

            if (Fill || Icon.Solid)
            {
                canvas.FillColor = Colour;
                canvas.FillPath(path);
            }

            canvas.DrawPath(path);
            canvas.RestoreState();
        }

        private static PathF? Parse(string data)
        {
            if (Cache.TryGetValue(data, out var cached)) return cached;
            PathF? path;
            try { path = PathBuilder.Build(data); }
            catch (Exception) { path = null; }
            Cache[data] = path;
            return path;
        }
    }
}
