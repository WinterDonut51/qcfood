using Microsoft.Maui.Controls.Shapes;

namespace QCFood.Controls;

public sealed class SlidingSegments : ContentView
{
    private static readonly Color Accent = Color.FromArgb("#0072CE");
    private static readonly Color Track = Color.FromArgb("#C3CDD8");
    private static readonly Color Ink = Color.FromArgb("#15202B");
    private static readonly Color Muted = Color.FromArgb("#5C6B7A");

    private const double SegmentHeight = 32;
    private const double Pad = 3;

    private readonly Grid _grid = new();
    private readonly Border _thumb;
    private Label[] _labels = Array.Empty<Label>();
    private int _selected;
    private bool _ready;

    public SlidingSegments()
    {
        HeightRequest = SegmentHeight + Pad * 2;

        _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        _thumb = new Border
        {
            BackgroundColor = Colors.White,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 9 },
            Padding = 0,
            HorizontalOptions = LayoutOptions.Start,
            IsVisible = false
        };

        Content = new Border
        {
            BackgroundColor = Track,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 11 },
            Padding = new Thickness(Pad),
            Content = _grid
        };

        _grid.SizeChanged += (_, _) => Place(false);
    }

    public event EventHandler<int>? SelectionChanged;

    public event EventHandler<int>? SelectionChanged;

    public int SelectedIndex
    {
        get => _selected;
        set => Select(value, true);
    }

    public void SetLabels(params string[] items)
    {
        _grid.ColumnDefinitions.Clear();
        _grid.Children.Clear();
        _grid.Children.Add(_thumb);

        for (var i = 0; i < items.Length; i++)
            _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        _labels = new Label[items.Length];

        for (var i = 0; i < items.Length; i++)
        {
            var label = new Label
            {
                Text = items[i],
                FontSize = 12,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                TextColor = Muted
            };

            Grid.SetColumn(label, i);
            _grid.Children.Add(label);
            _labels[i] = label;

            var index = i;
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => { Select(index, true); SelectionChanged?.Invoke(this, index); };
            label.GestureRecognizers.Add(tap);
        }

        _thumb.IsVisible = true;
        _ready = true;
        Select(_selected < items.Length ? _selected : 0, false);
    }

    private void FromTap(int i)
    {
        Select(i, true);
        SelectionChanged?.Invoke(this, i);
    }

    private void Select(int index, bool animate)
    {
        if (!_ready || index < 0 || index >= _labels.Length) return;

        var changed = index != _selected;
        _selected = index;

        for (var i = 0; i < _labels.Length; i++)
        {
            var on = i == index;
            _labels[i].TextColor = on ? Ink : Muted;
            _labels[i].FontAttributes = on ? FontAttributes.Bold : FontAttributes.None;
        }

        Place(animate && changed);
    }

    private void Place(bool animate)
    {
        if (!_ready || _labels.Length == 0) return;

        var width = _grid.Width;
        if (width <= 0) return;

        var column = width / _labels.Length;
        _thumb.WidthRequest = column;
        _thumb.HeightRequest = SegmentHeight;

        var target = _selected * column;

        if (animate && _thumb.TranslationX != target)
        {
            _ = _thumb.TranslateTo(target, 0, 150, Easing.CubicOut);
        }
        else
        {
            _thumb.TranslationX = target;
        }
    }
}