using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;
using QCFood.Resources.Styles;

namespace QCFood.Controls;

/// <summary>
/// Shared building blocks: the one animation style (PLAN.txt 1.7), chips (1.3) and the
/// grey uppercase sheet section label (1.4).
/// </summary>
public static class QcUi
{
    /// <summary>Out: quarter spin, shrink, fade. About 0.15 s.</summary>
    public static async Task PopOutAsync(VisualElement v)
    {
        if (QcTabBar.AnimationsOff()) { v.IsVisible = false; return; }
        await Task.WhenAll(
            v.RotateToAsync(v.Rotation + 90, 150, Easing.CubicIn),
            v.ScaleToAsync(0.2, 150, Easing.CubicIn),
            v.FadeToAsync(0, 150, Easing.CubicIn));
        v.IsVisible = false;
        v.Rotation = 0;
    }

    /// <summary>In: pop from small, overshoot to about 110 %, settle with a little bounce.</summary>
    public static async Task PopInAsync(VisualElement v)
    {
        v.IsVisible = true;
        if (QcTabBar.AnimationsOff()) { v.Scale = 1; v.Opacity = 1; return; }
        v.Scale = 0.2;
        v.Opacity = 0;
        _ = v.FadeToAsync(1, 120);
        await v.ScaleToAsync(1.1, 150, Easing.CubicOut);
        await v.ScaleToAsync(1.0, 110, Easing.SpringOut);
    }

    /// <summary>Swaps one view's content with the out/in pair.</summary>
    public static async Task SwapAsync(VisualElement v, Action change)
    {
        await PopOutAsync(v);
        change();
        await PopInAsync(v);
    }

    public static Label SectionLabel(string text) => new()
    {
        Text = text.ToUpperInvariant(),
        FontSize = 11,
        CharacterSpacing = 0.7,
        TextColor = QcPalette.Muted,
        Margin = new Thickness(0, 12, 0, 4)
    };

    /// <summary>Chip: selected = soft grey fill, unselected = hairline outline.</summary>
    public static Border Chip(string text, bool on, Action tapped, string? id = null, int icon = 0)
    {
        var content = new HorizontalStackLayout { Spacing = 5 };
        if (icon > 0) content.Children.Add(new AppIconView(icon, 14) { VerticalOptions = LayoutOptions.Center });
        content.Children.Add(new Label
        {
            Text = text,
            FontSize = 13,
            FontFamily = on ? "OpenSansSemibold" : "OpenSansRegular",
            TextColor = QcPalette.Ink,
            VerticalOptions = LayoutOptions.Center,
            LineBreakMode = LineBreakMode.NoWrap
        });

        var chip = new Border
        {
            AutomationId = id,
            Padding = new Thickness(12, 6),
            Margin = new Thickness(0, 0, 6, 6),
            StrokeThickness = 1,
            Stroke = on ? QcPalette.Track : QcPalette.Stroke,
            BackgroundColor = on ? QcPalette.Track : Colors.White,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Content = content
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => tapped();
        chip.GestureRecognizers.Add(tap);
        FlexLayout.SetGrow(chip, 0);
        FlexLayout.SetShrink(chip, 0);
        FlexLayout.SetBasis(chip, FlexBasis.Auto);
        return chip;
    }

    /// <summary>A wrapping chip row: no horizontal scrolling (1.5).</summary>
    public static FlexLayout ChipRow(string? id = null) => new()
    {
        AutomationId = id,
        Direction = FlexDirection.Row,
        Wrap = FlexWrap.Wrap,
        JustifyContent = FlexJustify.Start,
        AlignItems = FlexAlignItems.Center,
        AlignContent = FlexAlignContent.Start
    };

    /// <summary>Count chip "x2": small soft grey rounded chip after a food name.</summary>
    public static Border CountChip(int count) => new()
    {
        BackgroundColor = QcPalette.Track,
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = 8 },
        Padding = new Thickness(6, 0),
        VerticalOptions = LayoutOptions.Center,
        Content = new Label { Text = "x" + count, FontSize = 12, TextColor = QcPalette.Ink }
    };

    /// <summary>Small soft grey rounded square holding one icon.</summary>
    public static Border IconButton(int icon, Action tapped, string? id = null, bool round = false, double size = 36)
    {
        var b = new Border
        {
            AutomationId = id,
            WidthRequest = size, HeightRequest = size,
            BackgroundColor = QcPalette.Track,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = round ? size / 2 : 10 },
            VerticalOptions = LayoutOptions.Center,
            Content = new AppIconView(icon, 18) { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => tapped();
        b.GestureRecognizers.Add(tap);
        return b;
    }
}
