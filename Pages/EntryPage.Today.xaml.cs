using QCFood.Controls;
using QCFood.Resources.Styles;

namespace QCFood.Pages;

// D1 nutrient block (PLAN.txt D1): a 2 x 2 grid, each cell an icon (642-645 in its fixed
// nutrient colour, slightly larger than the text) then "1,200 / 13,470 kJ" in small grey.
// If energy is too wide for its column fat moves down a line (3 lines), and if still too
// wide, one nutrient per line. Tap an icon (or its figures) to sort the day by it; the
// chosen cell is lightly highlighted. Figures do not change colour (owner 2026-12-03).
public partial class EntryPage
{
    private static readonly string[] NutrientUnits = { "kJ", "g", "g", "g" };

    // Block order: energy, fat (top row), protein, carbs (bottom row), as drawn in the plan.
    private static readonly int[] BlockOrder = { 0, 2, 1, 3 };

    private readonly Border[] _cells = new Border[4];
    private readonly Label[] _cellText = new Label[4];

    private void BuildSummaryRows()
    {
        if (_cells[0] is not null) return;

        for (var n = 0; n < 4; n++)
        {
            var text = new Label { FontSize = 13, TextColor = QcPalette.Muted, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.NoWrap };
            var stack = new HorizontalStackLayout { Spacing = 5 };
            stack.Children.Add(new AppIconView(642 + n, 18) { VerticalOptions = LayoutOptions.Center });
            stack.Children.Add(text);

            var cell = new Border
            {
                AutomationId = "D1.n" + (642 + n),
                StrokeThickness = 0,
                BackgroundColor = Colors.Transparent,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
                Padding = new Thickness(4, 3),
                HorizontalOptions = LayoutOptions.Start,
                Content = stack
            };

            var mode = (EntrySortMode)(n + 1);
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await SetSortAsync(mode);
            cell.GestureRecognizers.Add(tap);

            _cells[n] = cell;
            _cellText[n] = text;
        }

        NutrientBlock.SizeChanged += (_, _) => LayoutBlock();
    }

    private void PaintSummary()
    {
        BuildSummaryRows();

        double[] values = { _totals.Kj, _totals.Protein, _totals.Fat, _totals.Carbs };
        double[] goals = { _goals.EnergyKj, _goals.ProteinG, _goals.FatG, _goals.CarbsG };

        for (var n = 0; n < 4; n++)
        {
            var v = n == 0 ? values[n].ToString("N0") : values[n].ToString("N0");
            _cellText[n].Text = goals[n] > 0
                ? $"{v} / {goals[n]:N0} {NutrientUnits[n]}"
                : $"{v} {NutrientUnits[n]}";
            _cells[n].BackgroundColor = (int)SortMode == n + 1 ? QcPalette.Track : Colors.Transparent;
        }

        LayoutBlock();
        PaintDayHeader();
    }

    /// <summary>2 x 2, then 3 lines (fat moves down), then 4 lines, by measured width.</summary>
    private void LayoutBlock()
    {
        var width = NutrientBlock.Width > 0 ? NutrientBlock.Width : Width - 32;
        if (width <= 0) width = 328;

        double Need(int n) => _cells[n].Measure(double.PositiveInfinity, double.PositiveInfinity).Width;
        var half = (width - NutrientBlock.ColumnSpacing) / 2;

        int[][] rows;
        if (Need(0) <= half && Need(2) <= half && Need(1) <= half && Need(3) <= half)
            rows = new[] { new[] { 0, 2 }, new[] { 1, 3 } };
        else if (Need(1) + Need(2) + NutrientBlock.ColumnSpacing <= width)
            rows = new[] { new[] { 0 }, new[] { 1, 2 }, new[] { 3 } };
        else
            rows = new[] { new[] { 0 }, new[] { 1 }, new[] { 2 }, new[] { 3 } };

        var key = string.Join("|", rows.Select(r => string.Join(",", r)));
        if (NutrientBlock.Children.Count == 4 && Equals(NutrientBlock.StyleId, key)) return;
        NutrientBlock.StyleId = key;

        NutrientBlock.Children.Clear();
        NutrientBlock.RowDefinitions.Clear();
        NutrientBlock.ColumnDefinitions.Clear();
        var twoColumns = rows[0].Length == 2;
        NutrientBlock.ColumnDefinitions.Add(new ColumnDefinition(twoColumns ? GridLength.Star : GridLength.Auto));
        NutrientBlock.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        for (var r = 0; r < rows.Length; r++)
        {
            NutrientBlock.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (var c = 0; c < rows[r].Length; c++)
            {
                var cell = _cells[rows[r][c]];
                Grid.SetRow(cell, r);
                Grid.SetColumn(cell, c);
                NutrientBlock.Children.Add(cell);
            }
        }
    }

    /// <summary>The 617 back icon after the title, popped in and out (1.7) on other days.</summary>
    private void PaintDayHeader()
    {
        var show = _viewDate.Date != DateTime.Today;
        if (show == BackToTodayIcon.IsVisible) return;
        _ = show ? QcUi.PopInAsync(BackToTodayIcon) : QcUi.PopOutAsync(BackToTodayIcon);
    }

    private async void OnBackToTodayTapped(object sender, TappedEventArgs e) =>
        await GoToDayAsync(0, DateTime.Today);

    private async void OnSortCloseTapped(object sender, TappedEventArgs e) => await ClearSortAsync();

    /// <summary>
    /// Keeps a row's name inside its own column. The name had a fixed 190 dp cap, so with a
    /// wide figure ("482,151 kJ") it ran under the copy + (Rev164 test). Now the cap is the
    /// column's real width less the x2 chip, and the name ends in an ellipsis.
    /// </summary>
    private void OnNameColumnSizeChanged(object? sender, EventArgs e)
    {
        if (sender is not VerticalStackLayout { Width: > 0 } column) return;
        if (column.Children.FirstOrDefault() is not HorizontalStackLayout line) return;
        if (line.Children.FirstOrDefault() is not Label name) return;

        var chip = line.Children.Count > 1 && line.Children[1] is View { IsVisible: true } c
            ? c.Measure(double.PositiveInfinity, double.PositiveInfinity).Width + line.Spacing
            : 0;
        var cap = Math.Max(40, column.Width - chip);
        if (Math.Abs(name.MaximumWidthRequest - cap) > 0.5) name.MaximumWidthRequest = cap;
    }
}
