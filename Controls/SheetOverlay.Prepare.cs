using Microsoft.Maui.Controls.Shapes;
using QCFood.Resources.Styles;

namespace QCFood.Controls;

// Bottom-sheet styling (PLAN.txt 1.4), applied the first time a card is shown.
public static partial class SheetOverlay
{
    private const double SwipeCloseDistance = 80;
    private const double MinDimStrip = 120;

    private static readonly HashSet<View> Prepared = new();

    /// <summary>Docks the card to the bottom, rounds the top, adds the grab handle and gestures.</summary>
    private static void Prepare(View overlay, Border card)
    {
        if (!Prepared.Add(card)) return;

        card.VerticalOptions = LayoutOptions.End;
        card.HorizontalOptions = LayoutOptions.Fill;
        card.Margin = new Thickness(0);
        card.StrokeThickness = 0;
        card.StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(24, 24, 0, 0) };
        card.BackgroundColor = Colors.White;
        card.Padding = new Thickness(16, 0, 16, Math.Max(card.Padding.Bottom, 14));

        // Always leave a dim strip above the sheet to tap (Rev164 test: the edit sheet
        // reached the status bar, so "tap the dim area" had nothing to tap).
        var designMax = card.MaximumHeightRequest;
        void Cap()
        {
            if (overlay.Height <= 0) return;
            var room = overlay.Height - MinDimStrip;
            card.MaximumHeightRequest = double.IsInfinity(designMax) || designMax <= 0 ? room : Math.Min(designMax, room);
        }
        overlay.SizeChanged += (_, _) => Cap();
        Cap();

        if (card.Content is View inner)
        {
            var grab = new Border
            {
                AutomationId = (string.IsNullOrEmpty(card.AutomationId) ? "sheet" : card.AutomationId) + ".grab",
                WidthRequest = 40, HeightRequest = 4,
                BackgroundColor = Color.FromArgb("#DDDDDD"),
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 2 },
                HorizontalOptions = LayoutOptions.Center,
                Margin = new Thickness(0, 8, 0, 8)
            };

            var host = new Grid { RowDefinitions = { new(GridLength.Auto), new(GridLength.Star) } };
            card.Content = null;
            host.Children.Add(grab);
            Grid.SetRow(inner, 1);
            host.Children.Add(inner);

            // Drag the handle strip down to close; a short drag springs back.
            var strip = new ContentView { HeightRequest = 28, VerticalOptions = LayoutOptions.Start, BackgroundColor = Colors.Transparent };
            host.Children.Add(strip);
            card.Content = host;

            var pan = new PanGestureRecognizer();
            pan.PanUpdated += async (_, e) =>
            {
                switch (e.StatusType)
                {
                    case GestureStatus.Running:
                        card.TranslationY = Math.Max(0, e.TotalY);
                        break;
                    case GestureStatus.Completed:
                    case GestureStatus.Canceled:
                        if (card.TranslationY > SwipeCloseDistance) await Dismiss(overlay, card);
                        else await card.TranslateToAsync(0, 0, 150, Easing.CubicOut);
                        break;
                }
            };
            strip.GestureRecognizers.Add(pan);
        }

        // A tap inside the card must not fall through to the dim area.
        card.GestureRecognizers.Add(new TapGestureRecognizer());

        if (overlay is Layout layout && layout.GestureRecognizers.Count == 0)
        {
            var dim = new TapGestureRecognizer();
            dim.Tapped += async (_, _) => await Dismiss(overlay, card);
            layout.GestureRecognizers.Add(dim);
        }
    }

    /// <summary>The round grey X used in every sheet title row.</summary>
    public static Border MakeCloseButton(string automationId, Func<Task> close)
    {
        var x = new Border
        {
            AutomationId = automationId,
            WidthRequest = 34, HeightRequest = 34,
            BackgroundColor = QcPalette.Track,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 17 },
            VerticalOptions = LayoutOptions.Center,
            Content = new AppIconView(AppIcons.Close, 16) { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await close();
        x.GestureRecognizers.Add(tap);
        return x;
    }
}
