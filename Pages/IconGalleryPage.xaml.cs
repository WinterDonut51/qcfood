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
    private static readonly Color Danger = Color.FromArgb("#D32F2F");
    private static readonly Color Track = Color.FromArgb("#EAEFF5");

    private static readonly (string No, string File, string Size, string Where, bool Tab)[] Icons =
    {
        ("601", "reset_cross.png", "\u00D836", "Entry header, shown when not today or a sort is on", false),
        ("602", "pencil.png", "\u00D836", "Library header", false),
        ("603", "tab_entry.png", "26", "tab bar", true),
        ("604", "tab_library.png", "26", "tab bar", true),
        ("605", "tab_history.png", "26", "tab bar", true),
        ("606", "tab_profile.png", "26", "tab bar", true),
        ("607", "fab_assistant.png", "\u00D858", "Entry FAB, disabled until an AI key exists", false)
    };

    private sealed record ButtonSpec(
        string No, string Text, string Size, string Where,
        bool Primary, bool Danger = false, bool Disabled = false,
        bool GreyFill = false, string? Route = null);

    private static readonly ButtonSpec[] ButtonSpecs =
    {
        new("001", "Add", "148 \u00D7 50", "Library add sheet", true, Route: "//library?sheet=add"),
        new("002", "Cancel", "148 \u00D7 44", "Library add sheet", false, Route: "//library?sheet=add"),
        new("003", "Save", "148 \u00D7 38", "Library ingredient form", true, Route: "//library?sheet=form"),
        new("004", "Delete", "148 \u00D7 38", "Library ingredient form, editing only", false, Danger: true, Route: "//library?sheet=form"),
        new("005", "Add, disabled", "148 \u00D7 50", "Style state only", true, Disabled: true),
        new("006", "Add, no key", "148 \u00D7 50", "Entry FAB before an AI key", true, GreyFill: true, Route: "//entry"),
        new("007", "Today", "137 \u00D7 40", "Entry calendar sheet", true, Route: "//entry?sheet=calendar"),
        new("008", "Close", "137 \u00D7 40", "Entry calendar sheet", false, Route: "//entry?sheet=calendar"),
        new("009", "Today", "137 \u00D7 40", "History calendar sheet", true, Route: "//history?sheet=calendar"),
        new("010", "Close", "137 \u00D7 40", "History calendar sheet", false, Route: "//history?sheet=calendar"),
        new("011", "Delete", "148 \u00D7 44", "Entry edit sheet", false, Danger: true, Route: "//entry?sheet=edit"),
        new("013", "Save changes", "148 \u00D7 50", "Entry edit sheet", true, Route: "//entry?sheet=edit"),
        new("014", "Save recipe", "164 \u00D7 50", "Recipe editor", true, Route: "recipe-editor"),
        new("015", "Delete recipe", "164 \u00D7 44", "Recipe editor, editing only", false, Danger: true, Route: "recipe-editor"),
        new("016", "Make Recipe", "148 \u00D7 50", "Library recipe detail", true, Route: "//library?sheet=recipe"),
        new("017", "Delete this recipe", "148 \u00D7 44", "Library recipe detail", false, Danger: true, Route: "//library?sheet=recipe"),
        new("018", "Data Delete", "148 \u00D7 44", "Profile", false, Danger: true, Route: "//profile"),
        new("021", "Open icon gallery", "148 \u00D7 50", "Profile", true, Route: "//profile"),
        new("022", "Open Profile", "140 \u00D7 50", "Assistant", true, Route: "assistant"),
        new("023", "Done", "auto \u00D7 38", "Recipe editor ingredient picker", false, Route: "recipe-editor?sheet=picker"),
        new("024", "Add", "148 \u00D7 50", "Entry edit sheet", true, Route: "//entry?sheet=edit")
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
        BuildButtons();
        BuildManagerChips();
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

    private void BuildButtons()
    {
        foreach (var spec in ButtonSpecs)
            ButtonHost.Children.Add(MakeButtonSample(spec));
    }

    private View MakeButtonSample(ButtonSpec spec)
    {
        var button = new Button
        {
            Text = spec.Text,
            Style = (Style)Application.Current!.Resources[spec.Primary ? "QC_ButtonPrimary" : "QC_ButtonGhost"],
            HeightRequest = 38,
            CornerRadius = 12,
            FontSize = 14,
            HorizontalOptions = LayoutOptions.Fill
        };

        if (spec.Danger) button.TextColor = Danger;
        if (spec.Disabled) button.IsEnabled = false;
        if (spec.GreyFill)
        {
            button.BackgroundColor = Track;
            button.TextColor = Muted;
        }

        if (!spec.Disabled && !spec.GreyFill)
        {
            button.Pressed += OnFxSqueezeDown;
            button.Released += OnFxSqueezeUp;
        }

        var caption = new Label
        {
            Text = $"{spec.No}  {spec.Size}   {spec.Text}. {spec.Where}",
            FontSize = 9,
            TextColor = Muted
        };

        var stack = new VerticalStackLayout { Spacing = 2, Margin = new Thickness(0, 0, 0, 4) };
        stack.Children.Add(button);
        stack.Children.Add(caption);

        if (spec.Route is null) return stack;

        // The Button swallows taps, so the gesture goes on it as well as the caption.
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await Shell.Current.GoToAsync(spec.Route);
        button.GestureRecognizers.Add(tap);
        caption.GestureRecognizers.Add(tap);
        return stack;
    }

    private void BuildManagerChips()
    {
        ManagerChipHost.Children.Add(MakeManagerChip("012", "pencil.png", null, "\u00D834, icon 18 \u00B7 label manager"));
        ManagerChipHost.Children.Add(MakeManagerChip("019", null, "\u00D7", "\u00D834, glyph 20 \u00B7 custom labels only"));
        ManagerChipHost.Children.Add(MakeManagerChip("020", null, "+", "\u00D834, glyph 19 \u00B7 label manager"));
    }

    private View MakeManagerChip(string no, string? image, string? glyph, string caption)
    {
        var circle = new Border
        {
            BackgroundColor = glyph == "\u00D7" ? Color.FromArgb("#FBE4E4") : AccentSoft,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 17 },
            WidthRequest = 34,
            HeightRequest = 34,
            Padding = 0
        };

        if (image is not null)
        {
            circle.Content = new Image
            {
                Source = image,
                WidthRequest = 18,
                HeightRequest = 18,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
        }
        else
        {
            circle.Content = new Label
            {
                Text = glyph,
                FontSize = glyph == "\u00D7" ? 20 : 19,
                FontAttributes = FontAttributes.Bold,
                TextColor = glyph == "\u00D7" ? Danger : Accent,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
        }

        var stack = new VerticalStackLayout { Spacing = 3, Margin = new Thickness(0, 0, 12, 10) };
        stack.Children.Add(circle);
        stack.Children.Add(new Label { Text = no, FontSize = 10, FontAttributes = FontAttributes.Bold, TextColor = Accent, HorizontalTextAlignment = TextAlignment.Center });
        stack.Children.Add(new Label { Text = caption, FontSize = 9, TextColor = Muted, HorizontalTextAlignment = TextAlignment.Center });

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await Shell.Current.GoToAsync("//library?sheet=labels");
        circle.GestureRecognizers.Add(tap);
        stack.GestureRecognizers.Add(tap);
        return stack;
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