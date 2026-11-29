namespace QCFood.Charts;

/// <summary>
/// A single rounded bar: a full-width track with the filled portion on top.
///
/// Painting the track here, rather than leaving it to the page, gives the
/// unfilled remainder one explicit colour that covers whatever rail sits
/// behind the GraphicsView. The radius never exceeds half the drawn length,
/// so no stray brackets appear at the ends.
/// </summary>
public sealed class ProgressBarDrawable : IDrawable
{
    /// <summary>0 to 1. Values outside the range are clamped.</summary>
    public double Fraction { get; set; }

    /// <summary>Colour of the filled portion.</summary>
    public Color Fill { get; set; } = Color.FromArgb("#12B76A");

    /// <summary>
    /// Colour of the remainder still to go. Deliberately darker than the page
    /// so the gap reads clearly against a white card.
    /// </summary>
    public Color Track { get; set; } = Color.FromArgb("#C3CDD8");

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var width = dirtyRect.Width;
        var height = dirtyRect.Height;

        if (width <= 0 || height <= 0) return;

        var radius = height / 2f;

        canvas.FillColor = Track;
        canvas.FillRoundedRectangle(0, 0, width, height, radius);

        var filled = (float)Math.Clamp(Fraction, 0, 1) * width;

        if (filled <= 0.5f) return;

        var fillRadius = Math.Min(radius, filled / 2f);

        canvas.FillColor = Fill;
        canvas.FillRoundedRectangle(0, 0, filled, height, fillRadius);
    }
}