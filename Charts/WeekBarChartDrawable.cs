using System.Globalization;

namespace QCFood.Charts;

/// <summary>
/// Seven-day bar chart spanning the full card width.
///
///  - one grey dashed reference line: the average of the days with data
///  - one solid red stepped goal line with smooth diagonal transitions
///  - the average reading lives in the page header, not on the canvas
///  - selecting a bar opens a bubble: larger number on top, smaller below,
///    goal always red. Tapping that bubble opens the day, so BubbleHit
///    exposes its bounds for hit-testing.
/// </summary>
public sealed class WeekBarChartDrawable : IDrawable
{
    private static readonly Color AxisInk = Color.FromArgb("#94A1B0");
    private static readonly Color AverageInk = Color.FromArgb("#A9B6C4");
    private static readonly Color TargetInk = Color.FromArgb("#D32F2F");
    private static readonly Color EmptyInk = Color.FromArgb("#EDF2F8");
    private static readonly Color BaselineInk = Color.FromArgb("#CDD8E3");
    private static readonly Color BubbleInk = Color.FromArgb("#15202B");

    public double[] Values { get; set; } = new double[7];
    public double[] Targets { get; set; } = new double[7];
    public string[] DayLetters { get; set; } = new string[7];
    public string[] DayNumbers { get; set; } = new string[7];

    public double BackValue { get; set; }
    public double BackTarget { get; set; }
    public string BackLetter { get; set; } = string.Empty;
    public string BackNumber { get; set; } = string.Empty;

    public double ForwardValue { get; set; }
    public double ForwardTarget { get; set; }
    public string ForwardLetter { get; set; } = string.Empty;
    public string ForwardNumber { get; set; } = string.Empty;

    public double Offset { get; set; }

    public Color BarColor { get; set; } = Color.FromArgb("#0072CE");
    public Color BubbleFill { get; set; } = Color.FromArgb("#F5F7FA");
    public Color BubbleEdge { get; set; } = Color.FromArgb("#E1E7EE");
    public string Unit { get; set; } = string.Empty;

    public int SelectedIndex { get; set; } = -1;

    /// <summary>Bounds of the open bubble in chart coordinates. Empty when none.</summary>
    public RectF BubbleHit { get; private set; } = RectF.Zero;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        BubbleHit = RectF.Zero;

        var width = dirtyRect.Width;
        var height = dirtyRect.Height;

        if (width <= 0 || height <= 0) return;

        const float topBand = 6f;
        const float labelBand = 26f;

        var chartTop = topBand;
        var chartBottom = height - labelBand;
        var chartHeight = chartBottom - chartTop;

        if (chartHeight < 30) return;

        var peak = 0.0;

        for (var i = 0; i < 7; i++)
        {
            if (Values[i] > peak) peak = Values[i];
            if (Targets[i] > peak) peak = Targets[i];
        }

        if (BackValue > peak) peak = BackValue;
        if (ForwardValue > peak) peak = ForwardValue;

        var axisMax = NiceCeiling(peak);
        if (axisMax <= 0) axisMax = 1;

        var slot = width / 7f;
        var barWidth = slot * 0.5f;

        float YFor(double value) => chartBottom - (float)(value / axisMax) * chartHeight;

        canvas.StrokeDashPattern = null;
        canvas.StrokeColor = BaselineInk;
        canvas.StrokeSize = 1f;
        canvas.DrawLine(0, chartBottom, width, chartBottom);

        var counted = 0;
        var sum = 0.0;

        for (var i = 0; i < 7; i++)
        {
            if (Values[i] > 0) { sum += Values[i]; counted++; }
        }

        if (counted > 0)
        {
            var y = YFor(sum / counted);

            canvas.StrokeColor = AverageInk;
            canvas.StrokeSize = 1f;
            canvas.StrokeDashPattern = new float[] { 4f, 5f };
            canvas.DrawLine(0, y, width, y);
            canvas.StrokeDashPattern = null;
        }

        canvas.SaveState();
        canvas.ClipRectangle(0, 0, width, height);
        canvas.Translate((float)(Offset * slot), 0);

        for (var i = -1; i <= 7; i++)
        {
            var value = i < 0 ? BackValue : i > 6 ? ForwardValue : Values[i];

            var barHeight = (float)(value / axisMax) * chartHeight;
            if (barHeight < 4) barHeight = value > 0 ? 4 : 0;

            var x = slot * i + (slot - barWidth) / 2f;
            var y = chartBottom - barHeight;

            if (x + barWidth < -slot || x > width + slot) continue;

            canvas.FillColor = value > 0 ? BarColor : EmptyInk;
            canvas.FillRoundedRectangle(x, y, barWidth, Math.Max(barHeight, 3f), 4f);

            var letter = i < 0 ? BackLetter : i > 6 ? ForwardLetter : DayLetters[i];
            var number = i < 0 ? BackNumber : i > 6 ? ForwardNumber : DayNumbers[i];

            canvas.FontColor = AxisInk;
            canvas.FontSize = 10f;

            canvas.DrawString(letter, slot * i, chartBottom + 3, slot, 13,
                HorizontalAlignment.Center, VerticalAlignment.Top);

            canvas.FontColor = Color.FromArgb("#B6C1CD");
            canvas.FontSize = 9f;

            canvas.DrawString(number, slot * i, chartBottom + 15, slot, 13,
                HorizontalAlignment.Center, VerticalAlignment.Top);
        }

        DrawGoalLine(canvas, slot, chartHeight, chartBottom, axisMax);

        canvas.RestoreState();

        DrawBubble(canvas, slot, width, chartHeight, chartBottom, axisMax);
    }

    private void DrawGoalLine(
        ICanvas canvas, float slot, float chartHeight, float chartBottom, double axisMax)
    {
        float YFor(double value) => chartBottom - (float)(value / axisMax) * chartHeight;

        var targets = new double[8];
        targets[0] = BackTarget;

        for (var i = 0; i < 7; i++) targets[i + 1] = Targets[i];

        canvas.StrokeColor = TargetInk;
        canvas.StrokeSize = 1.8f;
        canvas.StrokeDashPattern = null;

        var start = 0;

        while (start < 8)
        {
            if (targets[start] <= 0) { start++; continue; }

            var path = new PathF();
            var y = YFor(targets[start]);

            path.MoveTo(slot * (start - 1), y);

            var j = start;

            while (j < 7)
            {
                var next = targets[j + 1];
                if (next <= 0) break;

                var ny = YFor(next);
                var boundary = slot * j;

                if (Math.Abs(next - targets[j]) < 0.5 || Math.Abs(ny - y) < 0.5)
                {
                    path.LineTo(boundary, ny);
                }
                else
                {
                    var run = Math.Min(slot * 0.16f, 5f);

                    path.LineTo(boundary - run, y);
                    path.LineTo(boundary + run, ny);
                }

                y = ny;
                j++;
            }

            path.LineTo(slot * j, y);
            canvas.DrawPath(path);

            start = j + 1;
        }
    }

    /// <summary>
    /// Two numbers, larger on top. Goal always red, intake always ink.
    /// Width is measured from this chart's own strings with only a small
    /// margin, so the bubble stays tight. The whole bubble is the tap target.
    /// </summary>
    private void DrawBubble(
        ICanvas canvas, float slot, float width, float chartHeight,
        float chartBottom, double axisMax)
    {
        if (SelectedIndex is < 0 or >= 7) return;

        var value = Values[SelectedIndex];
        var goal = Targets[SelectedIndex];
        var hasGoal = goal > 0;

        var valueText = $"{Format(value)} {Unit}".Trim();
        var goalText = hasGoal ? $"{Format(goal)} {Unit}".Trim() : string.Empty;

        string topText;
        string bottomText;
        bool topRed;
        bool bottomRed;

        if (!hasGoal)
        {
            topText = valueText;
            bottomText = string.Empty;
            topRed = false;
            bottomRed = false;
        }
        else if (goal >= value)
        {
            topText = goalText;
            bottomText = valueText;
            topRed = true;
            bottomRed = false;
        }
        else
        {
            topText = valueText;
            bottomText = goalText;
            topRed = false;
            bottomRed = true;
        }

        // tight fit: text width plus a small, even inset
        var widest = hasGoal ? Math.Max(topText.Length, bottomText.Length) : topText.Length;
        var bubbleWidth = Math.Max(40f, widest * 6.3f + 12f);
        var bubbleHeight = hasGoal ? 38f : 24f;

        var centerX = slot * SelectedIndex + slot / 2f;
        var left = Math.Clamp(centerX - bubbleWidth / 2f, 0f, Math.Max(width - bubbleWidth, 0f));

        var barHeight = (float)(value / axisMax) * chartHeight;
        var top = chartBottom - barHeight - bubbleHeight - 8f;
        if (top < 0) top = 0;

        canvas.FillColor = BubbleFill;
        canvas.FillRoundedRectangle(left, top, bubbleWidth, bubbleHeight, 7f);

        canvas.StrokeColor = BubbleEdge;
        canvas.StrokeSize = 1f;
        canvas.DrawRoundedRectangle(left, top, bubbleWidth, bubbleHeight, 7f);

        canvas.FontSize = 11f;

        canvas.FontColor = topRed ? TargetInk : BubbleInk;
        canvas.DrawString(topText, left, top + 4f, bubbleWidth, 15f,
            HorizontalAlignment.Center, VerticalAlignment.Top);

        if (hasGoal)
        {
            canvas.FontColor = bottomRed ? TargetInk : BubbleInk;
            canvas.DrawString(bottomText, left, top + 20f, bubbleWidth, 15f,
                HorizontalAlignment.Center, VerticalAlignment.Top);
        }

        BubbleHit = new RectF(left, top, bubbleWidth, bubbleHeight);
    }

    private double NiceCeiling(double value)
    {
        if (value <= 0) return 1;

        var step = Unit == "kJ" ? 500.0 : 10.0;

        return Math.Ceiling(value / step) * step;
    }

    private string Format(double value) =>
        Unit == "kJ"
            ? value.ToString("N0", CultureInfo.CurrentCulture)
            : value.ToString("0.#", CultureInfo.CurrentCulture);
}