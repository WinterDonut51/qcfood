using Microsoft.Maui.Controls.Shapes;
using QCFood.Resources.Styles;

namespace QCFood.Controls;

/// <summary>
/// C1 Create new (from the + tab): Log food, New ingredient, New recipe. A self-contained
/// bottom sheet laid over a tab page. The page sets the three actions.
/// </summary>
public sealed class CreateSheet : Grid
{
    private readonly Border _panel;

    public Func<Task>? LogFood { get; set; }
    public Func<Task>? NewIngredient { get; set; }
    public Func<Task>? NewRecipe { get; set; }

    public CreateSheet()
    {
        IsVisible = false;
        ZIndex = 40;
        BackgroundColor = Color.FromArgb("#40000000");

        var rows = new VerticalStackLayout { Spacing = 0 };
        rows.Children.Add(Row("C1.1", AppIcons.LogFood, "Log food", "Add something you ate", () => LogFood, first: true));
        rows.Children.Add(Row("C1.2", AppIcons.Ingredient, "New ingredient", "Type in a food from its label", () => NewIngredient));
        rows.Children.Add(Row("C1.3", AppIcons.Recipe, "New recipe", "Combine foods from your library", () => NewRecipe));

        var title = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto) }, Margin = new Thickness(0, 0, 0, 6) };
        title.Children.Add(new Label { Text = "Create new", FontFamily = "OpenSansSemibold", FontSize = 18, TextColor = QcPalette.Ink, VerticalOptions = LayoutOptions.Center });
        var x = SheetOverlay.MakeCloseButton("C1.X", CloseAsync);
        Grid.SetColumn(x, 1);
        title.Children.Add(x);

        _panel = new Border
        {
            AutomationId = "C1",
            Padding = new Thickness(16, 0, 16, 24),
            Content = new VerticalStackLayout { Children = { title, rows } }
        };
        Children.Add(_panel);
        SheetOverlay.OnDismiss(this, CloseAsync);
    }

    private View Row(string id, int icon, string text, string sub, Func<Func<Task>?> action, bool first = false)
    {
        var grid = new Grid
        {
            AutomationId = id,
            ColumnSpacing = 12,
            Padding = new Thickness(0, 10),
            BackgroundColor = Colors.White,
            ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) }
        };
        grid.Children.Add(new Border
        {
            WidthRequest = 36, HeightRequest = 36,
            BackgroundColor = QcPalette.Track,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Content = new AppIconView(icon, 20) { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
        });
        var texts = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center };
        texts.Children.Add(new Label { Text = text, FontSize = 15, TextColor = QcPalette.Ink });
        texts.Children.Add(new Label { Text = sub, FontSize = 12, TextColor = QcPalette.Muted });
        Grid.SetColumn(texts, 1);
        grid.Children.Add(texts);
        var chev = new AppIconView(AppIcons.ChevronRight, 18, QcPalette.Muted) { VerticalOptions = LayoutOptions.Center };
        Grid.SetColumn(chev, 2);
        grid.Children.Add(chev);

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            await CloseAsync();
            var run = action();
            if (run is not null) await run();
        };
        grid.GestureRecognizers.Add(tap);

        if (first) return grid;
        return new VerticalStackLayout { Children = { new BoxView { HeightRequest = 1, Color = QcPalette.Stroke }, grid } };
    }

    public Task OpenAsync() => SheetOverlay.ShowAsync(this, _panel, 400);

    public Task CloseAsync() => SheetOverlay.HideAsync(this, _panel, 400);
}
