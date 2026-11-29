using System.Globalization;

namespace QCFood.Charts;

/// <summary>
/// Seven-day bar chart spanning the full card width, so the bars sit centred.
///
/// Average and goal are printed as a small legend at the top right instead of in a
/// right-hand gutter, which is what previously pushed the plot off-centre. The goal
/// line covers the visible window only and stops at the plot edge.
/// </summary>
public sealed class WeekBarChartDrawable : IDrawable
{
    private static readonly Color AxisInk = Color.FromArgb("#94A1B0");
    private static readonly Color AverageInk = Color.FromArgb("#A9B6C4");
    private static readonly Color TargetInk = Color.FromArgb("#D32F2F");
    private static readonly Color EmptyInk = Color.FromArgb("#EDF2F8");
    private static readonly Color BaselineInk = Color.FromArgb("#CDD8E3");
    private static readonly Color GridInk = Color.FromArgb("#EDF1F6");
    private static readonly Color BubbleStroke = Color.FromArgb("#D8E1EA");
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
    public bool ShowGoalLabel { get; set; } = true;

    public Color BarColor { get; set; } = Color.FromArgb("#0072CE");
    public string Unit { get; set; } = string.Empty;

    public int SelectedIndex { get; set; } = -1;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var width = dirtyRect.Width;
        var height = dirtyRect.Height;

        if (width <= 0 || height <= 0) return;

        const float legendBand = 26f;
        const float labelBand = 28f;

        var chartTop = legendBand;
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

        canvas.StrokeSize = 1f;
        canvas.StrokeColor = GridInk;
        canvas.StrokeDashPattern = new float[] { 3f, 4f };

        for (var step = 1; step <= 2; step++)
        {
            var y = chartBottom - (float)(step / 3.0 * chartHeight);
            canvas.DrawLine(0, y, width, y);
        }

        canvas.StrokeDashPattern = null;

        var counted = 0;
        var sum = 0.0;

        for (var i = 0; i < 7; i++)
        {
            if (Values[i] > 0) { sum += Values[i]; counted++; }
        }

        var average = counted > 0 ? sum / counted : 0;

        if (counted > 0)
        {
            var y = YFor(average);

            canvas.StrokeColor = AverageInk;
            canvas.StrokeSize = 1f;
            canvas.StrokeDashPattern = new float[] { 4f, 5f };
            canvas.DrawLine(0, y, width, y);
            canvas.StrokeDashPattern = null;
        }

        canvas.StrokeColor = BaselineInk;
        canvas.StrokeSize = 1f;
        canvas.DrawLine(0, chartBottom, width, chartBottom);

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

        DrawLegend(canvas, width, counted > 0 ? average : 0, counted, Targets[6]);
        DrawBubble(canvas, slot, width, chartHeight, chartBottom, axisMax);
    }

    /// <summary>Goal and average as a top-right legend, so no right-hand gutter is needed.</summary>
    private void DrawLegend(ICanvas canvas, float width, double average, int counted, double goal)
    {
        var y = 8f;
        var x = width;

        canvas.FontSize = 9.5f;

        if (goal > 0)
        {
            var text = $"goal {Format(goal)}";
            var w = text.Length * 5.3f;

            canvas.FontColor = TargetInk;
            canvas.DrawString(text, x - w, y, w, 13,
                HorizontalAlignment.Right, VerticalAlignment.Top);

            x -= w + 12;
        }

        if (counted > 0)
        {
            var text = $"avg {Format(average)}";
            var w = text.Length * 5.3f;

            canvas.FontColor = AverageInk;
            canvas.DrawString(text, x - w, y, w, 13,
                HorizontalAlignment.Right, VerticalAlignment.Top);
        }
    }

    /// <summary>Stepped goal line across the visible window only.</summary>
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

    private void DrawBubble(
        ICanvas canvas, float slot, float width, float chartHeight,
        float chartBottom, double axisMax)
    {
        if (SelectedIndex is < 0 or >= 7) return;

        var value = Values[SelectedIndex];
        var label = $"{Format(value)} {Unit}".Trim();

        var bubbleWidth = Math.Max(54f, label.Length * 6.8f);
        var centerX = slot * SelectedIndex + slot / 2f;
        var left = Math.Clamp(centerX - bubbleWidth / 2f, 0f, Math.Max(width - bubbleWidth, 0f));

        var barHeight = (float)(value / axisMax) * chartHeight;
        var top = chartBottom - barHeight - 34f;
        if (top < 0) top = 0;

        canvas.FillColor = Colors.White;
        canvas.FillRoundedRectangle(left, top, bubbleWidth, 24f, 6f);

        canvas.StrokeColor = BubbleStroke;
        canvas.StrokeSize = 1f;
        canvas.DrawRoundedRectangle(left, top, bubbleWidth, 24f, 6f);

        canvas.FontColor = BubbleInk;
        canvas.FontSize = 11f;

        canvas.DrawString(label, left, top + 5f, bubbleWidth, 15f,
            HorizontalAlignment.Center, VerticalAlignment.Top);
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