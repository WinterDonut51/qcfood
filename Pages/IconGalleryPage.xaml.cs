using System.Collections.Generic;
using Microsoft.Maui.Controls.Shapes;

namespace QCFood.Pages;

public partial class IconGalleryPage : ContentPage
{
    private static readonly Color Accent = Color.FromArgb("#0072CE");
    private static readonly Color AccentSoft = Color.FromArgb("#E7F1FB");
    private static readonly Color Plain = Color.FromArgb("#FFFFFF");
    private static readonly Color Edge = Color.FromArgb("#E2E8F0");
    private static readonly Color Ink = Color.FromArgb("#15202B");
    private static readonly Color Muted = Color.FromArgb("#5C6B7A");

    private static readonly (string Name, string File, double Size)[] Icons =
    {
        ("pencil", "pencil.png", 18),
        ("1", "pencil1.png", 18),
        ("2", "pencil2.png", 18),
        ("3", "pencil3.png", 18),
        ("4", "pencil4.png", 18),
        ("5", "pencil5.png", 18),
        ("a", "pencil_a.png", 18),
        ("b", "pencil_b.png", 18),
        ("entry", "tab_entry.png", 16),
        ("library", "tab_library.png", 16),
        ("history", "tab_history.png", 16),
        ("profile", "tab_profile.png", 16),
        ("assist", "tab_assistant.png", 16),
        ("fab", "fab_assistant.png", 24)
    };

    public IconGalleryPage()
    {
        InitializeComponent();

        ChipHost.Children.Add(Chip("Bag", true, 9, 5));
        ChipHost.Children.Add(Chip("Drinks", false, 9, 5));
        ChipHost.Children.Add(Chip("Freeze", false, 9, 5));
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
                    StrokeShape = new RoundRectangle { CornerRadius = fill ? 10 : 9 },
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
            Padding = round ? 0 : new Thickness(0, 8),
            Content = new Label
            {
                Text = "g",
                FontSize = 12,
                TextColor = Plain,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            }
        };

        var ml = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = round ? size / 2 : 10 },
            Stroke = Edge,
            BackgroundColor = Plain,
            WidthRequest = size,
            HeightRequest = round ? size : -1,
            Padding = round ? 0 : new Thickness(0, 8),
            Content = new Label
            {
                Text = "ml",
                FontSize = 12,
                TextColor = Muted,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            }
        };

        Grid.SetColumn(ml, 1);
        host.Children.Add(g);
        host.Children.Add(ml);

        var left = g;
        var right = ml;

        var tapG = new TapGestureRecognizer();
        tapG.Tapped += (_, _) => Pick(true);
        left.GestureRecognizers.Add(tapG);

        var tapM = new TapGestureRecognizer();
        tapM.Tapped += (_, _) => Pick(false);
        right.GestureRecognizers.Add(tapM);

        void Pick(bool grams)
        {
            left.BackgroundColor = grams ? Accent : Plain;
            left.Stroke = grams ? Accent : Edge;
            ((Label)left.Content).TextColor = grams ? Plain : Muted;

            right.BackgroundColor = grams ? Plain : Accent;
            right.Stroke = grams ? Edge : Accent;
            ((Label)right.Content).TextColor = grams ? Muted : Plain;
        }
    }

    private void BuildIcons()
    {
        foreach (var icon in Icons)
        {
            var stack = new VerticalStackLayout
            {
                Spacing = 3,
                WidthRequest = 62,
                Margin = new Thickness(0, 0, 4, 8)
            };

            stack.Children.Add(new Border
            {
                BackgroundColor = AccentSoft,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 18 },
                WidthRequest = 36,
                HeightRequest = 36,
                HorizontalOptions = LayoutOptions.Center,
                Padding = 0,
                Content = new Image
                {
                    Source = icon.File,
                    Aspect = Aspect.AspectFit,
                    WidthRequest = icon.Size,
                    HeightRequest = icon.Size,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                }
            });

            stack.Children.Add(new Label
            {
                Text = icon.Name,
                FontSize = 9,
                TextColor = Muted,
                HorizontalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.TailTruncation
            });

            ImageHost.Children.Add(stack);
        }
    }

    private async void OnBackTapped(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}