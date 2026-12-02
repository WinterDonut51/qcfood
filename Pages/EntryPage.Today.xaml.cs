using QCFood.Charts;
using QCFood.Models;
using QCFood.Resources.Styles;

namespace QCFood.Pages;

// Today nutrient summary after exchange/Today.png: one row per nutrient with its colour
// bar, ring and figures. Energy only in kJ. Ring rules: PLAN.txt section 2, D1 RINGS.
public partial class EntryPage
{
    private static readonly (string Name, Color Colour, string Unit)[] Nutrients =
    {
        ("Energy",  Color.FromArgb("#FA7E1E"), "kJ"),
        ("Protein", Color.FromArgb("#D62976"), "g"),
        ("Fat",     Color.FromArgb("#E8A317"), "g"),
        ("Carbs",   Color.FromArgb("#4F5BD5"), "g"),
    };

    private readonly NutrientRingDrawable[] _rings =
        Nutrients.Select(n => new NutrientRingDrawable { Colour = n.Colour }).ToArray();

    private readonly GraphicsView?[] _ringViews = new GraphicsView?[4];
    private readonly Label?[] _ringValues = new Label?[4];

    private void BuildSummaryRows()
    {
        if (_ringViews[0] is not null) return;

        for (var i = 0; i < Nutrients.Length; i++)
        {
            var (name, colour, _) = Nutrients[i];

            var bar = new BoxView { Color = colour, WidthRequest = 5, CornerRadius = 3, Margin = new Thickness(0, 4) };
            var label = new Label { Text = name, FontFamily = "OpenSansSemibold", FontSize = 16, TextColor = QcPalette.Ink, VerticalOptions = LayoutOptions.Center };
            var ring = new GraphicsView { Drawable = _rings[i], WidthRequest = 30, HeightRequest = 30, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
            var value = new Label { FontSize = 15, VerticalOptions = LayoutOptions.Center, HorizontalTextAlignment = TextAlignment.End };

            Place(bar, i, 0); Place(label, i, 1); Place(ring, i, 2); Place(value, i, 3);

            _ringViews[i] = ring;
            _ringValues[i] = value;
        }

        // Tapping Energy or Protein still sorts the day by it, as the old bars did.
        AddSortTap(0, EntrySortMode.Energy, "D1.2");
        AddSortTap(1, EntrySortMode.Protein, "D1.3");
    }

    private void Place(View view, int row, int column)
    {
        Grid.SetRow(view, row);
        Grid.SetColumn(view, column);
        NutrientRows.Children.Add(view);
    }

    private void AddSortTap(int row, EntrySortMode mode, string id)
    {
        // A transparent BoxView paints black on Android; a ContentView stays clear.
        var hit = new ContentView { BackgroundColor = Colors.Transparent, AutomationId = id };
        Grid.SetColumnSpan(hit, 4);
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await SetSortAsync(mode);
        hit.GestureRecognizers.Add(tap);
        Place(hit, row, 0);
        Grid.SetColumnSpan(hit, 4);
    }

    /// <summary>Over a limit = red cross; the protein ring is a star only on a good day.</summary>
    private void PaintSummary()
    {
        BuildSummaryRows();

        double[] values = { _totals.Kj, _totals.Protein, _totals.Fat, _totals.Carbs };
        double[] goals = { _goals.EnergyKj, _goals.ProteinG, _goals.FatG, _goals.CarbsG };

        bool Over(int i) => goals[i] > 0 && values[i] > goals[i];
        var anyOver = Over(0) || Over(2) || Over(3);
        var goodDay = !anyOver && goals[1] > 0 && values[1] >= goals[1];

        for (var i = 0; i < 4; i++)
        {
            var ring = _rings[i];
            ring.Fraction = goals[i] > 0 ? values[i] / goals[i] : 0;
            ring.State = i == 1
                ? (goodDay ? NutrientRingDrawable.RingState.Star : NutrientRingDrawable.RingState.Filling)
                : (Over(i) ? NutrientRingDrawable.RingState.Over : NutrientRingDrawable.RingState.Filling);
            _ringViews[i]!.Invalidate();

            var (_, colour, unit) = Nutrients[i];
            var over = i != 1 && Over(i);
            var figure = new FormattedString();
            figure.Spans.Add(new Span { Text = values[i].ToString("N0"), FontFamily = "OpenSansSemibold", TextColor = over ? QcPalette.Danger : colour });
            figure.Spans.Add(new Span { Text = goals[i] > 0 ? $" / {goals[i]:N0} {unit}" : $" {unit}", TextColor = over ? QcPalette.Danger : QcPalette.Ink });
            _ringValues[i]!.FormattedText = figure;
        }

        PaintMealChips();
    }
}
