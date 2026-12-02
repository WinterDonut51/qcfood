using Microsoft.Maui.Layouts;
using QCFood.Controls;
using QCFood.Resources.Styles;
using QCFood.Services;
using RoundRectangle = Microsoft.Maui.Controls.Shapes.RoundRectangle;

namespace QCFood.Pages;

// Icon picker grid (L6): "Automatic" first, then the 100 icons under their category headings.
public partial class LibraryPage
{
    private void BuildIconGrid(string? query)
    {
        IconHost.Children.Clear();

        var selected = FormShownIcon()?.Id ?? 0;
        var guess = FormGuess();

        // "Automatic" comes first, so a manual pick can always be undone.
        if (string.IsNullOrWhiteSpace(query))
            IconHost.Children.Add(MakeAutomaticChip(guess));

        var matches = FoodIcons.Search(query).ToList();

        if (matches.Count == 0)
        {
            IconHost.Children.Add(new Label { Text = "No icon matches that.", FontSize = 12, TextColor = QcPalette.Muted });
            return;
        }

        foreach (var group in matches.GroupBy(i => i.Category))
        {
            IconHost.Children.Add(new Label
            {
                Text = FoodIcons.Categories[group.Key].ToUpperInvariant(),
                FontSize = 11,
                CharacterSpacing = 0.6,
                TextColor = QcPalette.Muted,
                Margin = new Thickness(0, 10, 0, 2)
            });

            // FlexLayout wraps, so nothing scrolls sideways.
            var row = new FlexLayout { Wrap = FlexWrap.Wrap, Direction = FlexDirection.Row, JustifyContent = FlexJustify.Start };

            foreach (var icon in group)
                row.Children.Add(MakeIconCell(icon, icon.Id == selected, icon.Id == guess?.Id));

            IconHost.Children.Add(row);
        }
    }

    private View MakeIconCell(FoodIcon icon, bool selected, bool isGuess)
    {
        var view = new FoodIconView(30) { HorizontalOptions = LayoutOptions.Center };
        view.Show(icon);

        var stack = new VerticalStackLayout { Spacing = 2, HorizontalOptions = LayoutOptions.Center };
        stack.Children.Add(view);
        stack.Children.Add(new Label
        {
            Text = icon.Name,
            FontSize = 10,
            TextColor = QcPalette.Muted,
            HorizontalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.TailTruncation,
            MaxLines = 1
        });

        var cell = new Border
        {
            AutomationId = $"L6.{icon.Id}",
            WidthRequest = 64,
            HeightRequest = 62,
            Padding = new Thickness(2, 6, 2, 2),
            Margin = new Thickness(0, 0, 2, 2),
            StrokeThickness = isGuess && !selected ? 1.5 : 0,
            Stroke = QcPalette.Accent,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            BackgroundColor = selected ? QcPalette.Tint : Colors.Transparent,
            Content = stack
        };

        var id = icon.Id;
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await PickIconAsync(id);
        cell.GestureRecognizers.Add(tap);
        return cell;
    }

    private View MakeAutomaticChip(FoodIcon? guess)
    {
        var automatic = _formIconId == 0;

        var chip = new Border
        {
            AutomationId = "L6.auto",
            Padding = new Thickness(12, 8),
            StrokeThickness = 1,
            Stroke = automatic ? QcPalette.Accent : QcPalette.Stroke,
            BackgroundColor = automatic ? QcPalette.Tint : Colors.White,
            StrokeShape = new RoundRectangle { CornerRadius = 18 },
            Content = new Label
            {
                Text = guess is null ? "Automatic (no match yet)" : $"Automatic: best guess ({guess.Name})",
                FontSize = 13,
                TextColor = automatic ? QcPalette.Accent : QcPalette.Ink
            }
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await PickIconAsync(0);
        chip.GestureRecognizers.Add(tap);
        return chip;
    }
}
