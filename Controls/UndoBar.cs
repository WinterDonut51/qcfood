using Microsoft.Maui.Controls.Shapes;

namespace QCFood.Controls;

/// <summary>
/// D5 Undo bar (PLAN.txt 1.8): black bar, white text, "Undo" on the right, shown for
/// 4 seconds after every delete and every "Copied to today". There is no "Are you sure?"
/// anywhere. Without an undo action it is a plain message bar.
/// </summary>
public sealed class UndoBar : ContentView
{
    private const int ShowMs = 4000;

    private readonly Label _text;
    private readonly Label _undo;
    private Func<Task>? _action;
    private CancellationTokenSource? _cts;

    public UndoBar()
    {
        IsVisible = false;
        VerticalOptions = LayoutOptions.End;
        Margin = new Thickness(16, 0, 16, 12);
        ZIndex = 50;

        _text = new Label { AutomationId = "D5.text", TextColor = Colors.White, FontSize = 14, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.TailTruncation };
        _undo = new Label
        {
            AutomationId = "D5.undo",
            Text = "Undo",
            TextColor = Color.FromArgb("#C9B8FF"),
            FontFamily = "OpenSansSemibold",
            FontSize = 14,
            Padding = new Thickness(12, 6, 0, 6),
            VerticalOptions = LayoutOptions.Center
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await UndoAsync();
        _undo.GestureRecognizers.Add(tap);

        var grid = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto) } };
        grid.Children.Add(_text);
        Grid.SetColumn(_undo, 1);
        grid.Children.Add(_undo);

        Content = new Border
        {
            AutomationId = "D5",
            BackgroundColor = Color.FromArgb("#1C1C1E"),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(14, 8),
            Content = grid
        };
    }

    /// <summary>Shows the bar. <paramref name="undo"/> null = message only.</summary>
    public async void Show(string message, Func<Task>? undo = null)
    {
        _action = undo;
        _text.Text = message;
        Console.WriteLine($"QCFOOD undo-bar \"{message}\" undo={(undo is not null)}");
        _undo.IsVisible = undo is not null;

        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        Opacity = 0;
        TranslationY = 20;
        IsVisible = true;
        _ = this.FadeToAsync(1, 150);
        _ = this.TranslateToAsync(0, 0, 150, Easing.CubicOut);
        TestTrace.Positions(this, 300);

        try
        {
            await Task.Delay(ShowMs, token);
            await this.FadeToAsync(0, 150);
            IsVisible = false;
            _action = null;
        }
        catch (TaskCanceledException) { }
    }

    private async Task UndoAsync()
    {
        var action = _action;
        _action = null;
        _cts?.Cancel();
        IsVisible = false;
        if (action is not null) await action();
    }
}
