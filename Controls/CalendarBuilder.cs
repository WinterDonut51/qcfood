using QCFood.Models;
using QCFood.Services;
using QCFood.Resources.Styles;

namespace QCFood.Controls;

/// <summary>
/// Builds a month grid into an existing Grid.
///
/// BuildAsync fetches the month then calls Build. Build takes pre-fetched data, which
/// lets pages cache a month and reopen it with no database work at all.
///
/// Day states:
///  - under energy goal   : green disc, green fill, green outline
///  - over energy goal    : red fill, no outline, red cross reaching the disc edge
///  - data but no goal    : small blue dot
///  - protein target met  : flexed-arm emoji at the bottom right
/// </summary>
public static class CalendarBuilder
{
    private static readonly Color Ink = QcPalette.Ink;
    private static readonly Color MutedInk = Color.FromArgb("#9AA7B4");
    private static readonly Color Accent = QcPalette.Accent;
    private static readonly Color Good = QcPalette.Good;
    private static readonly Color Over = QcPalette.Danger;
    private static readonly Color GoodFill = Color.FromArgb("#DFF5E8");
    private static readonly Color OverFill = Color.FromArgb("#FBE4E4");
    private static readonly Color WeekBand = Color.FromArgb("#ECEFF4");

    private const double DiscSize = 32;
    private const double CrossSize = 32;   // equal to DiscSize so the tips meet the ring
    private const double CellHeight = 56;
    private const double EmojiSize = 24;

    public static async Task BuildAsync(
        Grid host,
        DateTime month,
        LogService log,
        TargetService targets,
        DayOfWeek weekStart,
        DateTime? highlightWeek,
        DateTime today,
        Action<DateTime> onPick)
    {
        var monthStart = new DateTime(month.Year, month.Month, 1);
        var dayCount = DateTime.DaysInMonth(monthStart.Year, monthStart.Month);

        var totals = await log.GetRangeTotalsAsync(monthStart, dayCount);
        var goals = await targets.GetRangeAsync(monthStart, dayCount);

        Build(host, monthStart, totals, goals, weekStart, highlightWeek, today, onPick);
    }

    public static void Build(
        Grid host,
        DateTime month,
        Dictionary<DateTime, NutritionTotals> totals,
        Dictionary<DateTime, DailyTargets> goals,
        DayOfWeek weekStart,
        DateTime? highlightWeek,
        DateTime today,
        Action<DateTime> onPick)
    {
        var monthStart = new DateTime(month.Year, month.Month, 1);
        Console.WriteLine($"QCFOOD calendar month={monthStart:yyyy-MM}"); // read by tools\uitest.ps1

        host.Children.Clear();
        host.RowDefinitions.Clear();
        host.ColumnDefinitions.Clear();

        for (var c = 0; c < 7; c++)
            host.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        host.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        for (var c = 0; c < 7; c++)
        {
            var day = (DayOfWeek)(((int)weekStart + c) % 7);

            var header = new Label
            {
                Text = day.ToString()[..1],
                FontSize = 11,
                TextColor = MutedInk,
                HorizontalTextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 4)
            };

            Grid.SetRow(header, 0);
            Grid.SetColumn(header, c);
            host.Children.Add(header);
        }

        var daysInMonth = DateTime.DaysInMonth(monthStart.Year, monthStart.Month);
        var leading = ((int)monthStart.DayOfWeek - (int)weekStart + 7) % 7;
        var rows = (int)Math.Ceiling((leading + daysInMonth) / 7.0);

        for (var r = 0; r < rows; r++)
            host.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        if (highlightWeek is DateTime week)
        {
            var weekFrom = week.Date;
            var weekEnd = week.Date.AddDays(6);

            for (var r = 0; r < rows; r++)
            {
                int? minCol = null;
                int? maxCol = null;

                for (var d = 1; d <= daysInMonth; d++)
                {
                    var date = new DateTime(monthStart.Year, monthStart.Month, d);

                    if (date < weekFrom || date > weekEnd) continue;

                    var slot = leading + d - 1;
                    if (slot / 7 != r) continue;

                    var col = slot % 7;

                    if (minCol is null || col < minCol) minCol = col;
                    if (maxCol is null || col > maxCol) maxCol = col;
                }

                if (minCol is null || maxCol is null) continue;

                var band = new Border
                {
                    BackgroundColor = WeekBand,
                    StrokeThickness = 0,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                    Margin = new Thickness(0, 1, 0, 1)
                };

                Grid.SetRow(band, r + 1);
                Grid.SetColumn(band, minCol.Value);
                Grid.SetColumnSpan(band, maxCol.Value - minCol.Value + 1);

                host.Children.Add(band);
            }
        }

        for (var d = 1; d <= daysInMonth; d++)
        {
            var date = new DateTime(monthStart.Year, monthStart.Month, d);
            var slot = leading + d - 1;

            var dayTotals = totals.TryGetValue(date, out var t) ? t : NutritionTotals.Zero;
            var dayGoals = goals.TryGetValue(date, out var g) ? g : DailyTargets.Empty;

            var hasData = dayTotals.Kj > 0 || dayTotals.Protein > 0
                || dayTotals.Fat > 0 || dayTotals.Carbs > 0;

            var cell = MakeCell(date, dayTotals, dayGoals, hasData, date.Date == today, onPick);

            Grid.SetRow(cell, 1 + slot / 7);
            Grid.SetColumn(cell, slot % 7);
            host.Children.Add(cell);
        }

        // New cells, new positions (tests tap days by their label).
        if (host.IsVisible && host.Parent is Element p) TestTrace.Positions(Top(p), 300);
    }

    private static Element Top(Element e)
    {
        while (e.Parent is Element p && e is not Page) e = p;
        return e;
    }

    private static View MakeCell(
        DateTime date,
        NutritionTotals totals,
        DailyTargets goals,
        bool hasData,
        bool isToday,
        Action<DateTime> onPick)
    {
        // Test label: today's cell is "D2.today", the others "D2.day.<day of month>".
        var root = new Grid { HeightRequest = CellHeight, AutomationId = isToday ? "D2.today" : $"D2.day.{date.Day}" };

        var hasEnergyGoal = goals.EnergyKj > 0;
        var underGoal = hasEnergyGoal && totals.Kj <= goals.EnergyKj;

        if (hasData && hasEnergyGoal)
        {
            root.Children.Add(new Microsoft.Maui.Controls.Shapes.Ellipse
            {
                Fill = new SolidColorBrush(underGoal ? GoodFill : OverFill),
                Stroke = underGoal ? new SolidColorBrush(Good) : new SolidColorBrush(Colors.Transparent),
                StrokeThickness = underGoal ? 1.6 : 0,
                WidthRequest = DiscSize,
                HeightRequest = DiscSize,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            });

            if (!underGoal)
            {
                var cross = new Grid
                {
                    WidthRequest = CrossSize,
                    HeightRequest = CrossSize,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                };

                cross.Children.Add(new BoxView
                {
                    Color = Over,
                    WidthRequest = CrossSize,
                    HeightRequest = 2.6,
                    Rotation = 45,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                });

                cross.Children.Add(new BoxView
                {
                    Color = Over,
                    WidthRequest = CrossSize,
                    HeightRequest = 2.6,
                    Rotation = -45,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                });

                root.Children.Add(cross);
            }
        }

        var stack = new VerticalStackLayout
        {
            Spacing = 1,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };

        stack.Children.Add(new Label
        {
            Text = date.Day.ToString(),
            FontSize = 13,
            FontAttributes = isToday ? FontAttributes.Bold : FontAttributes.None,
            TextColor = isToday ? Accent : Ink,
            HorizontalTextAlignment = TextAlignment.Center
        });

        if (hasData && !hasEnergyGoal)
        {
            stack.Children.Add(new BoxView
            {
                Color = Accent,
                WidthRequest = 4,
                HeightRequest = 4,
                CornerRadius = 2,
                HorizontalOptions = LayoutOptions.Center
            });
        }

        root.Children.Add(stack);

        if (hasData && goals.ProteinG > 0 && totals.Protein >= goals.ProteinG * 0.9)
        {
            root.Children.Add(new Label
            {
                Text = "💪",
                FontSize = EmojiSize,
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.End,
                Margin = new Thickness(0, 0, -3, -2)
            });
        }

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => onPick(date);
        root.GestureRecognizers.Add(tap);

        return root;
    }
}