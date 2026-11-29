namespace QCFood.Charts;

/// <summary>
/// A single rounded fill, drawn rather than composed from views. Nothing behind it,
/// no clips, no corner-radius edge cases - so no stray brackets can appear at the ends.
/// </summary>
public sealed class ProgressBarDrawable : IDrawable
{
    public double Fraction { get; set; }

    public Color Fill { get; set; } = Color.FromArgb("#12B76A");

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var width = dirtyRect.Width;
        var height = dirtyRect.Height;

        if (width <= 0 || height <= 0) return;

        var filled = (float)Math.Clamp(Fraction, 0, 1) * width;
        if (filled <= 0.5f) return;

        // Never let the radius exceed half the drawn length.
        var radius = Math.Min(height / 2f, filled / 2f);

        canvas.FillColor = Fill;
        canvas.FillRoundedRectangle(0, 0, filled, height, radius);
    }
}