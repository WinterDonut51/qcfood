using System.Collections.Generic;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;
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
        ("603", "tab_entry.png", "26", "tab bar", true),
        ("604", "tab_library.png", "26", "tab bar", true),
        ("605", "tab_history.png", "26", "tab bar", true),
        ("606", "tab_profile.png", "26", "tab bar", true)
    };

    public IconGalleryPage()
    {
        InitializeComponent();

        AddChip("Bag", true, 9, 5);
        AddChip("Drinks", false, 9, 5);
        AddChip("Freezer", false, 9, 5);
        AddChip("Fridge", false, 9, 5);
        AddChip("Meat", false, 9, 5);
        AddChip("Pantry", false, 9, 5);
        AddChip("FrozenDesserts", false, 9, 5);

        FormChipHost.Children.Add(MakeChip("Bag", true, 11, 6));
        FormChipHost.Children.Add(MakeChip("Drinks", false, 11, 6));
        FormChipHost.Children.Add(MakeChip("Fridge", true, 11, 6));

        TogToggle.SetLabels("Ingredients", "Recipes");
        RawToggle.SetLabels("Raw", "Cooked");
        MealToggle.SetLabels("Breakfast", "Lunch", "Dinner");

        Units(UnitHost, 34, 0);

        BuildIcons();
        BuildCharts();
        BuildIdeas();
    }

    private static string Clip(string name) =>
        string.IsNullOrEmpty(name) ? name
        : name.Length <= 8 ? name
        : name.Substring(0, 8) + "\u2026";

    private void AddChip(string text, bool selected, double hpad, double vpad)
    {
        var chip = MakeChip(text, selected, hpad, vpad);
        FlexLayout.SetGrow(chip, 0);
        FlexLayout.SetShrink(chip, 0);
        FlexLayout.SetBasis(chip, FlexBasis.Auto);
        ChipHost.Children.Add(chip);
    }

    private Border MakeChip(string text, bool selected, double hpad, double vpad)
    {
        var label = new Label
        {
            Text = Clip(text),
            FontSize = 12,
            MaxLines = 1,
            TextColor = selected ? Plain : Ink
        };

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

    private void Units(Grid host, int size, int active)
    {
        host.ColumnDefinitions.Clear();
        host.Children.Clear();

        var items = new[] { "g", "ml" };
        var borders = new List<Border>();

        for (var i = 0; i < items.Length; i++)
        {
            host.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

            var text = new Label
            {
                Text = items[i],
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            };

            var border = new Border
            {
                WidthRequest = size,
                HeightRequest = size,
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = size / 2 },
                Padding = 0,
                Content = text
            };

            Grid.SetColumn(border, i);
            host.Children.Add(border);
            borders.Add(border);

            var index = i;
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => UnitPaint(borders, index);
            border.GestureRecognizers.Add(tap);
        }

        UnitPaint(borders, active);
    }

    private static void UnitPaint(List<Border> borders, int active)
    {
        for (var i = 0; i < borders.Count; i++)
        {
            var on = i == active;
            borders[i].BackgroundColor = on ? Accent : Plain;
            borders[i].Stroke = on ? Accent : Edge;
            if (borders[i].Content is Label t) t.TextColor = on ? Plain : Muted;
        }
    }

    private void BuildIcons()
    {
        foreach (var icon in Icons)
        {
            var stack = new VerticalStackLayout { Spacing = 3, WidthRequest = 72, Margin = new Thickness(0, 0, 4, 8) };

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
                var box = new Grid { HeightRequest = 44, WidthRequest = 56, BackgroundColor = Plain, HorizontalOptions = LayoutOptions.Center };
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

            stack.Children.Add(new Label { Text = icon.No, FontSize = 10, FontAttributes = FontAttributes.Bold, TextColor = Accent, HorizontalTextAlignment = TextAlignment.Center });
            stack.Children.Add(new Label { Text = icon.Size, FontSize = 9, TextColor = Ink, HorizontalTextAlignment = TextAlignment.Center });
            stack.Children.Add(new Label { Text = icon.Where, FontSize = 9, TextColor = Muted, HorizontalTextAlignment = TextAlignment.Center, LineBreakMode = LineBreakMode.TailTruncation });

            ImageHost.Children.Add(stack);
        }
    }

    private void BuildCharts()
    {
        BarA.Drawable = new ProgressBarDrawable { Fraction = 0.62, Fill = Color.FromArgb("#12B76A") };
        BarB.Drawable = new ProgressBarDrawable { Fraction = 0.09, Fill = Color.FromArgb("#12B76A") };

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

    private void BuildIdeas()
    {
        Round(IdeaRound, "701", "\u270E", "Rename");
        Round(IdeaRound, "702", "\u00D7", "Remove");
        Round(IdeaRound, "703", "+", "Add");
        Round(IdeaRound, "704", "\u2212", "Decrease");
        Round(IdeaRound, "705", "\u2713", "Confirm");
        Round(IdeaRound, "706", "\u22EF", "More");
        Round(IdeaRound, "707", "\u2605", "Favourite");
        Round(IdeaRound, "708", "\u21BB", "Repeat");

        Pill(IdeaChip, "709", "Bag", "Filled");
        Pill(IdeaChip, "710", "Freezer", "Long text");
        Pill(IdeaChip, "711", "FrozenDe\u2026", "Capped 8");
        Pill(IdeaChip, "712", "x2", "Count");
        Pill(IdeaChip, "713", "New", "Outlined");
        Pill(IdeaChip, "714", "\u00D7", "Remove");

        RoundUnits(IdeaUnit, "715", new[] { "g", "ml" }, 0, "Pair");
        RoundUnits(IdeaUnit, "716", new[] { "g", "ml", "ea" }, 1, "Triple");
        RoundUnits(IdeaUnit, "717", new[] { "1", "2", "3" }, 2, "Serves");
        RoundUnits(IdeaUnit, "718", new[] { "\u2212", "+" }, 0, "Stepper");
        RoundUnits(IdeaUnit, "719", new[] { "raw", "ck" }, 1, "Raw cooked");
        RoundUnits(IdeaUnit, "720", new[] { "kj", "cal" }, 0, "Energy");
    }

    private void Round(FlexLayout host, string no, string glyph, string caption)
    {
        var stack = new VerticalStackLayout { Spacing = 3, WidthRequest = 62, Margin = new Thickness(0, 0, 4, 10) };

        var circle = new Border
        {
            WidthRequest = 34,
            HeightRequest = 34,
            BackgroundColor = AccentSoft,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 17 },
            Padding = 0,
            HorizontalOptions = LayoutOptions.Center,
            Content = new Label
            {
                Text = glyph,
                FontSize = 17,
                FontAttributes = FontAttributes.Bold,
                TextColor = Accent,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            await circle.ScaleTo(0.92, 80, Easing.CubicIn);
            await circle.ScaleTo(1.0, 260, Easing.SpringOut);
        };
        circle.GestureRecognizers.Add(tap);

        stack.Children.Add(circle);
        stack.Children.Add(new Label { Text = no, FontSize = 10, FontAttributes = FontAttributes.Bold, TextColor = Accent, HorizontalTextAlignment = TextAlignment.Center });
        stack.Children.Add(new Label { Text = caption, FontSize = 8, TextColor = Muted, HorizontalTextAlignment = TextAlignment.Center });

        host.Children.Add(stack);
    }

    private void Pill(FlexLayout host, string no, string text, string caption)
    {
        var stack = new VerticalStackLayout { Spacing = 3, Margin = new Thickness(0, 0, 6, 10) };

        var border = new Border
        {
            StrokeThickness = 1,
            Stroke = Edge,
            BackgroundColor = Plain,
            StrokeShape = new RoundRectangle { CornerRadius = 15 },
            Padding = new Thickness(9, 5),
            HorizontalOptions = LayoutOptions.Start,
            Content = new Label { Text = text, FontSize = 12, TextColor = Ink, MaxLines = 1 }
        };

        FlexLayout.SetGrow(border, 0);
        FlexLayout.SetShrink(border, 0);
        FlexLayout.SetBasis(border, FlexBasis.Auto);

        stack.Children.Add(border);
        stack.Children.Add(new Label { Text = no, FontSize = 10, FontAttributes = FontAttributes.Bold, TextColor = Accent, HorizontalTextAlignment = TextAlignment.Center });
        stack.Children.Add(new Label { Text = caption, FontSize = 8, TextColor = Muted, HorizontalTextAlignment = TextAlignment.Center });

        host.Children.Add(stack);
    }

    private void RoundUnits(FlexLayout host, string no, string[] items, int active, string caption)
    {
        var stack = new VerticalStackLayout { Spacing = 3, Margin = new Thickness(0, 0, 8, 10) };
        var row = new HorizontalStackLayout { Spacing = 4 };
        var borders = new List<Border>();

        for (var i = 0; i < items.Length; i++)
        {
            var text = new Label
            {
                Text = items[i],
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            };

            var border = new Border
            {
                WidthRequest = 34,
                HeightRequest = 34,
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 17 },
                Padding = 0,
                Content = text
            };

            borders.Add(border);
            row.Children.Add(border);

            var index = i;
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => UnitPaint(borders, index);
            border.GestureRecognizers.Add(tap);
        }

        stack.Children.Add(row);
        stack.Children.Add(new Label { Text = no, FontSize = 10, FontAttributes = FontAttributes.Bold, TextColor = Accent, HorizontalTextAlignment = TextAlignment.Center });
        stack.Children.Add(new Label { Text = caption, FontSize = 8, TextColor = Muted, HorizontalTextAlignment = TextAlignment.Center });

        host.Children.Add(stack);
        UnitPaint(borders, active);
    }

    private void OnFxSqueezeDown(object sender, EventArgs e)
    {
        if (sender is VisualElement v) _ = v.ScaleTo(0.92, 80, Easing.CubicIn);
    }

    private void OnFxSqueezeUp(object sender, EventArgs e)
    {
        if (sender is VisualElement v) _ = v.ScaleTo(1.0, 260, Easing.SpringOut);
    }

    private async void OnBackTapped(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}