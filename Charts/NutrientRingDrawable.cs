namespace QCFood.Charts;

/// <summary>
/// The small ring in the Today nutrient summary. Fills clockwise from the top as the day's
/// total approaches its target. Limits (energy, fat, carbs) turn into a red cross once over;
/// the protein goal turns into a filled star, but only on a good day (protein met and every
/// limit still under). See PLAN.txt section 2, D1 RINGS.
/// </summary>
public sealed class NutrientRingDrawable : IDrawable
{
    public enum RingState { Filling, Over, Star }

    private static readonly Color TrackTint = Color.FromArgb("#EFEFEF");
    private static readonly Color OverRed = Color.FromArgb("#E5484D");

    public Color Colour { get; set; } = Color.FromArgb("#FA7E1E");
    public double Fraction { get; set; }
    public RingState State { get; set; }

    public void Draw(ICanvas canvas, RectF rect)
    {
        var side = Math.Min(rect.Width, rect.Height);
        var cx = rect.X + rect.Width / 2;
        var cy = rect.Y + rect.Height / 2;
        var stroke = side * 0.16f;
        var r = side / 2 - stroke / 2 - 1;

        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeSize = stroke;

        switch (State)
        {
            case RingState.Over:
                canvas.StrokeColor = OverRed;
                var d = r * 0.62f;
                canvas.DrawLine(cx - d, cy - d, cx + d, cy + d);
                canvas.DrawLine(cx + d, cy - d, cx - d, cy + d);
                return;

            case RingState.Star:
                canvas.FillColor = Colour;
                canvas.FillPath(Star(cx, cy, side / 2 - 1));
                return;
        }

        canvas.StrokeColor = TrackTint;
        canvas.DrawCircle(cx, cy, r);

        var f = (float)Math.Clamp(Fraction, 0, 1);
        if (f <= 0) return;

        canvas.StrokeColor = Colour;
        if (f >= 0.999f)
        {
            canvas.DrawCircle(cx, cy, r);
            return;
        }

        // MAUI arcs run anticlockwise from 3 o'clock; start at 12 and sweep clockwise.
        canvas.DrawArc(cx - r, cy - r, r * 2, r * 2, 90, 90 - 360 * f, true, false);
    }

    private static PathF Star(float cx, float cy, float outer)
    {
        var inner = outer * 0.45f;
        var path = new PathF();
        for (var i = 0; i < 10; i++)
        {
            var radius = i % 2 == 0 ? outer : inner;
            var angle = Math.PI / 2 + i * Math.PI / 5;
            var x = cx + (float)(radius * Math.Cos(angle));
            var y = cy - (float)(radius * Math.Sin(angle));
            if (i == 0) path.MoveTo(x, y); else path.LineTo(x, y);
        }
        path.Close();
        return path;
    }
}
