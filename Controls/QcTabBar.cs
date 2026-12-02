using Microsoft.Maui.Controls.Shapes;
using QCFood.Resources.Styles;

namespace QCFood.Controls;

/// <summary>
/// The app's own tab bar (PLAN.txt 2 TAB BAR, approach A): Today | Library | (+) | History |
/// Profile. Placed at the bottom of each of the four tab pages; the Shell bar is hidden.
/// The + animation lives in QcTabBar.Create.cs.
/// </summary>
public sealed partial class QcTabBar : ContentView
{
    public static readonly BindableProperty ActiveProperty = BindableProperty.Create(
        nameof(Active), typeof(string), typeof(QcTabBar), "entry",
        propertyChanged: (b, _, _) => ((QcTabBar)b).Paint());

    /// <summary>Route of the page this bar sits on: entry, library, history or profile.</summary>
    public string Active { get => (string)GetValue(ActiveProperty); set => SetValue(ActiveProperty, value); }

    /// <summary>Raised when the + is tapped. The page opens C1 Create new.</summary>
    public event EventHandler? CreateTapped;

    private readonly List<(string Route, Border Patch, View Icon, Label Text)> _tabs = new();
    private readonly Border _create;

    public QcTabBar()
    {
        var grid = new Grid
        {
            HeightRequest = 64,
            BackgroundColor = Colors.White,
            ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star), new(GridLength.Star), new(GridLength.Star), new(GridLength.Star) }
        };

        AddTab(grid, 0, "entry", "Today", AppIcons.Today);
        AddTab(grid, 1, "library", "Library", AppIcons.Library);
        AddTab(grid, 3, "history", "History", 0);
        AddTab(grid, 4, "profile", "Profile", AppIcons.Profile);

        _create = new Border
        {
            AutomationId = "T.C",
            WidthRequest = 52, HeightRequest = 52,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 26 },
            BackgroundColor = FadeStops[0],
            HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
            Content = new AppIconView(AppIcons.Add, 26, Colors.White) { Stroke = 2.4, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => CreateTapped?.Invoke(this, EventArgs.Empty);
        _create.GestureRecognizers.Add(tap);
        Grid.SetColumn(_create, 2);
        grid.Children.Add(_create);

        var line = new BoxView { HeightRequest = 1, Color = QcPalette.Stroke, VerticalOptions = LayoutOptions.Start };
        Grid.SetColumnSpan(line, 5);
        grid.Children.Add(line);

        Content = grid;
        Paint();

        Loaded += (_, _) => StartAnimation();
        Unloaded += (_, _) => StopAnimation();
    }

    private void AddTab(Grid grid, int column, string route, string title, int icon)
    {
        View iconView = icon > 0 ? new AppIconView(icon, 22) : new HistoryBars();
        var patch = new Border
        {
            Padding = new Thickness(12, 3),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            HorizontalOptions = LayoutOptions.Center,
            Content = iconView
        };
        var text = new Label { Text = title, FontSize = 11, HorizontalTextAlignment = TextAlignment.Center };
        var stack = new VerticalStackLayout
        {
            AutomationId = "T." + route,
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center,
            BackgroundColor = Colors.Transparent,
            Children = { patch, text }
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            if (route == Active) return;
            await Shell.Current.GoToAsync("//" + route);
        };
        stack.GestureRecognizers.Add(tap);
        Grid.SetColumn(stack, column);
        grid.Children.Add(stack);
        _tabs.Add((route, patch, iconView, text));
    }

    private void Paint()
    {
        foreach (var (route, patch, icon, text) in _tabs)
        {
            var on = route == Active;
            patch.BackgroundColor = on ? QcPalette.Tint : Colors.Transparent;
            text.TextColor = on ? QcPalette.Accent : QcPalette.Muted;
            if (icon is AppIconView a) { a.Colour = on ? QcPalette.Accent : QcPalette.Muted; a.Fill = false; }
            if (icon is HistoryBars h) h.Colour = on ? QcPalette.Accent : QcPalette.Muted;
        }
    }

    /// <summary>The current History icon: three solid rounded bars, middle one lighter.</summary>
    private sealed class HistoryBars : GraphicsView, IDrawable
    {
        private Color _colour = QcPalette.Muted;
        public Color Colour { get => _colour; set { _colour = value; Invalidate(); } }

        public HistoryBars()
        {
            Drawable = this;
            WidthRequest = 22; HeightRequest = 22;
            InputTransparent = true;
            BackgroundColor = Colors.Transparent;
        }

        public void Draw(ICanvas canvas, RectF rect)
        {
            var s = Math.Min(rect.Width, rect.Height) / 24f;
            canvas.FillColor = _colour;
            canvas.FillRoundedRectangle(4 * s, 12 * s, 3.6f * s, 8 * s, 1.2f * s);
            canvas.FillRoundedRectangle(16.4f * s, 10 * s, 3.6f * s, 10 * s, 1.2f * s);
            canvas.Alpha = 0.55f;
            canvas.FillRoundedRectangle(10.2f * s, 7 * s, 3.6f * s, 13 * s, 1.2f * s);
            canvas.Alpha = 1f;
        }
    }
}
