using System.Collections.Generic;
using Microsoft.Maui.Controls.Shapes;
using QCFood.Charts;

namespace QCFood.Pages;

public partial class IconGalleryPage : ContentPage
{
    private static readonly Color Accent = Color.FromArgb("#0072CE");
    private static readonly Color AccentSoft = Color.FromArgb("#E7F1FB");
    private static readonly Color Plain = Color.FromArgb("#FFFFFF");
    private static readonly Color Edge = Color.FromArgb("#E2E8F0");
    private static readonly Color Ink = Color.FromArgb("#15202B");
    private static readonly Color Muted = Color.FromArgb("#5C6B7A");

    private static readonly (string No, string File, string Size, string Where, bool Tab)[] Icons =
    {
        ("601", "fab_assistant.png", "\u00D858", "Entry FAB", false),
        ("602", "pencil.png", "\u00D836", "Library header", false),
        ("603", "tab_entry.png", "icon 26", "tab bar", true),
        ("604", "tab_library.png", "icon 26", "tab bar", true),
        ("605", "tab_history.png", "icon 26", "tab bar", true),
        ("606", "tab_profile.png", "icon 26", "tab bar", true)
    };

    public IconGalleryPage()
    {
        InitializeComponent();

        ChipHost.Children.Add(Chip("Bag", true, 9, 5));
        ChipHost.Children.Add(Chip("Drinks", false, 9, 5));
        ChipHost.Children.Add(Chip("Freezer", false, 9, 5));
        ChipHost.Children.Add(Chip("Fridge", false, 9, 5));
        ChipHost.Children.Add(Chip("Meat", false, 9, 5));
        ChipHost.Children.Add(Chip("Pantry", false, 9, 5));

        FormChipHost.Children.Add(Chip("Bag", true, 11, 6));
        FormChipHost.Children.Add(Chip("Drinks", false, 11, 6));
        FormChipHost.Children.Add(Chip("Fridge", true, 11, 6));

        Segment(TogHost, 3, false, new[] { "Ingredients", "Recipes" }, 0);
        Segment(RawHost, 4, false, new[] { "Raw", "Cooked" }, 0);
        Segment(MealHost, 6, true, new[] { "Breakfast", "Lunch", "Dinner" }, 0);

        Units(UnitHost, 42, false);
        Units(UnitSmallHost, 30, true);

        BuildIcons();
        BuildCharts();
    }

    private Border Chip(string text, bool selected, double hpad, double vpad)
    {
        var label = new Label { Text = text, FontSize = 12, TextColor = selected ? Plain : Ink };

        var border = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 15 },
            Padding = new Thickness(hpad, vpad),
            Margin = new Thickness(0, 0, 4, 4),
            BackgroundColor = selected ? Accent : Plain,
            Stroke = selected ? Accent : Edge,
            Content = label
        };

        var on = selected;
        var tap = new TapGestureRecognizer();

        tap.Tapped += (_, _) =>
        {
            on = !on;
            border.BackgroundColor = on ? Accent : Plain;
            border.Stroke = on ? Accent : Edge;
            label.TextColor = on ? Plain : Ink;
        };

        border.GestureRecognizers.Add(tap);
        return border;
    }

    private void Segment(Grid host, int spacing, bool fill, string[] labels, int active)
    {
        host.ColumnDefinitions.Clear();
        host.ColumnSpacing = spacing;
        host.Children.Clear();

        var borders = new List<Border>();
        var texts = new List<Label>();

        for (var i = 0; i < labels.Length; i++)
        {
            host.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

            var label = new Label
            {
                Text = labels[i],
                FontSize = 12,
                HorizontalTextAlignment = TextAlignment.Center
            };

            var border = fill
                ? new Border
                {
                    StrokeThickness = 1,
                    StrokeShape = new RoundRectangle { CornerRadius = 12 },
                    Padding = new Thickness(0, 9),
                    Content = label
                }
                : new Border
                {
                    StrokeThickness = 0,
                    StrokeShape = new RoundRectangle { CornerRadius = 9 },
                    Padding = new Thickness(0, 7),
                    Content = label
                };

            Grid.SetColumn(border, i);
            host.Children.Add(border);

            borders.Add(border);
            texts.Add(label);

            var index = i;
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => Paint(borders, texts, index, fill);
            border.GestureRecognizers.Add(tap);
        }

        Paint(borders, texts, active, fill);
    }

    private static void Paint(List<Border> borders, List<Label> texts, int active, bool fill)
    {
        for (var i = 0; i < borders.Count; i++)
        {
            var on = i == active;

            if (fill)
            {
                borders[i].BackgroundColor = on ? Accent : Plain;
                borders[i].Stroke = on ? Accent : Edge;
                texts[i].TextColor = on ? Plain : Ink;
            }
            else
            {
                borders[i].BackgroundColor = on ? Plain : Colors.Transparent;
                texts[i].TextColor = on ? Ink : Muted;
                texts[i].FontAttributes = on ? FontAttributes.Bold : FontAttributes.None;
            }
        }
    }

    private void Units(Grid host, int size, bool round)
    {
        host.ColumnDefinitions.Clear();
        host.Children.Clear();
        host.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        host.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

        var g = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = round ? size / 2 : 10 },
            Stroke = Accent,
            BackgroundColor = Accent,
            WidthRequest = size,
            HeightRequest = round ? size : -1,
            Padding = round ? new Thickness(0) : new Thickness(0, 8)
        };

        var gLabel = new Label
        {
            Text = "g",
            FontSize = 12,
            TextColor = Plain,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };

        g.Content = gLabel;

        var ml = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = round ? size / 2 : 10 },
            Stroke = Edge,
            BackgroundColor = Plain,
            WidthRequest = size,
            HeightRequest = round ? size : -1,
            Padding = round ? new Thickness(0) : new Thickness(0, 8)
        };

        var mlLabel = new Label
        {
            Text = "ml",
            FontSize = 12,
            TextColor = Muted,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };

        ml.Content = mlLabel;

        Grid.SetColumn(ml, 1);
        host.Children.Add(g);
        host.Children.Add(ml);

        void Pick(bool grams)
        {
            g.BackgroundColor = grams ? Accent : Plain;
            g.Stroke = grams ? Accent : Edge;
            gLabel.TextColor = grams ? Plain : Muted;

            ml.BackgroundColor = grams ? Plain : Accent;
            ml.Stroke = grams ? Edge : Accent;
            mlLabel.TextColor = grams ? Muted : Plain;
        }

        var tapG = new TapGestureRecognizer();
        tapG.Tapped += (_, _) => Pick(true);
        g.GestureRecognizers.Add(tapG);

        var tapM = new TapGestureRecognizer();
        tapM.Tapped += (_, _) => Pick(false);
        ml.GestureRecognizers.Add(tapM);
    }

    private void BuildIcons()
    {
        foreach (var icon in Icons)
        {
            var stack = new VerticalStackLayout
            {
                Spacing = 3,
                WidthRequest = 72,
                Margin = new Thickness(0, 0, 4, 8)
            };

            var image = new Image
            {
                Source = icon.File,
                Aspect = Aspect.AspectFit,
                WidthRequest = icon.Tab ? 26 : 18,
                HeightRequest = icon.Tab ? 26 : 18,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };

            if (icon.Tab)
            {
                var box = new Grid
                {
                    HeightRequest = 40,
                    WidthRequest = 56,
                    BackgroundColor = Plain,
                    HorizontalOptions = LayoutOptions.Center
                };

                box.Children.Add(image);
                stack.Children.Add(box);
            }
            else
            {
                stack.Children.Add(new Border
                {
                    BackgroundColor = AccentSoft,
                    StrokeThickness = 0,
                    StrokeShape = new RoundRectangle { CornerRadius = 18 },
                    WidthRequest = 36,
                    HeightRequest = 36,
                    HorizontalOptions = LayoutOptions.Center,
                    Padding = 0,
                    Content = image
                });
            }

            stack.Children.Add(new Label
            {
                Text = icon.No,
                FontSize = 10,
                FontAttributes = FontAttributes.Bold,
                TextColor = Accent,
                HorizontalTextAlignment = TextAlignment.Center
            });

            stack.Children.Add(new Label
            {
                Text = icon.Size,
                FontSize = 9,
                TextColor = Ink,
                HorizontalTextAlignment = TextAlignment.Center
            });

            stack.Children.Add(new Label
            {
                Text = icon.Where,
                FontSize = 9,
                TextColor = Muted,
                HorizontalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.TailTruncation
            });

            ImageHost.Children.Add(stack);
        }
    }

    private void BuildCharts()
    {
        BarA.Drawable = new ProgressBarDrawable
        {
            Fraction = 0.62,
            Fill = Color.FromArgb("#12B76A")
        };

        BarB.Drawable = new ProgressBarDrawable
        {
            Fraction = 0.09,
            Fill = Color.FromArgb("#12B76A")
        };

        WeekChart.Drawable = new WeekBarChartDrawable
        {
            BarColor = Color.FromArgb("#0072CE"),
            Unit = "kJ",
            Values = new double[] { 9200, 11800, 10400, 13200, 8100, 12600, 3012 },
            Targets = new double[] { 13000, 13000, 13000, 13000, 13000, 13500, 13470 },
            DayLetters = new[] { "M", "T", "W", "T", "F", "S", "S" },
            DayNumbers = new[] { "24", "25", "26", "27", "28", "29", "30" },
            BackValue = 11000,
            BackTarget = 13000,
            BackLetter = "S",
            BackNumber = "23",
            SelectedIndex = 6
        };
    }

    private void OnFxScaleDown(object sender, EventArgs e)
    {
        if (sender is Button b) _ = b.ScaleTo(0.94, 60, Easing.CubicOut);
    }

    private void OnFxScaleUp(object sender, EventArgs e)
    {
        if (sender is Button b) _ = b.ScaleTo(1.0, 120, Easing.CubicOut);
    }

    private void OnFxDimDown(object sender, EventArgs e)
    {
        if (sender is Button b) b.Opacity = 0.7;
    }

    private void OnFxDimUp(object sender, EventArgs e)
    {
        if (sender is Button b) b.Opacity = 1.0;
    }

    private void OnFxTintDown(object sender, EventArgs e)
    {
        if (sender is Button b) b.BackgroundColor = Color.FromArgb("#005A9E");
    }

    private void OnFxTintUp(object sender, EventArgs e)
    {
        if (sender is Button b) b.BackgroundColor = Color.FromArgb("#0072CE");
    }

    private void OnFxLiftDown(object sender, EventArgs e)
    {
        if (sender is Button b)
        {
            b.Shadow = new Shadow
            {
                Brush = Color.FromArgb("#0072CE"),
                Opacity = 0.45f,
                Radius = 16,
                Offset = new Point(0, 6)
            };
        }
    }

    private void OnFxLiftUp(object sender, EventArgs e)
    {
        if (sender is Button b)
        {
            b.Shadow = new Shadow
            {
                Brush = Colors.Black,
                Opacity = 0.10f,
                Radius = 6,
                Offset = new Point(0, 2)
            };
        }
    }

    private void OnFxEdgeDown(object sender, EventArgs e)
    {
        if (sender is Button b)
        {
            b.BorderColor = Color.FromArgb("#0072CE");
            b.BorderWidth = 2;
        }
    }

    private void OnFxEdgeUp(object sender, EventArgs e)
    {
        if (sender is Button b)
        {
            b.BorderColor = Color.FromArgb("#E2E8F0");
            b.BorderWidth = 1;
        }
    }

    private void OnFxSqueezeDown(object sender, EventArgs e)
    {
        if (sender is Button b) _ = b.ScaleTo(0.92, 80, Easing.CubicIn);
    }

    private void OnFxSqueezeUp(object sender, EventArgs e)
    {
        if (sender is Button b) _ = b.ScaleTo(1.0, 260, Easing.SpringOut);
    }

    private async void OnBackTapped(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}