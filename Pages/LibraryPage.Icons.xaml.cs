using Microsoft.Maui.Layouts;
using QCFood.Controls;
using QCFood.Models;
using QCFood.Resources.Styles;
using QCFood.Services;

namespace QCFood.Pages;

// Food icons on the ingredient form: the automatic best guess, and the picker (L6).
public partial class LibraryPage
{
    /// <summary>0 = automatic (guess from the name); any other value is the owner's pick.</summary>
    private int _formIconId;

    private CancellationTokenSource? _iconSearchCts;

    private FoodIcon? FormGuess() => FoodIcons.Guess(FormName.Text, FormBrand.Text);

    private FoodIcon? FormShownIcon() => _formIconId > 0 ? FoodIcons.Find(_formIconId) : FormGuess();

    /// <summary>Called from OpenForm and whenever the name or brand changes.</summary>
    private void PaintFormIcon()
    {
        var icon = FormShownIcon();
        FormIcon.Show(icon);
        Console.WriteLine($"QCFOOD form-icon id={icon?.Id ?? 0} auto={_formIconId == 0}"); // read by tools\uitest.ps1

        FormIconName.Text = icon is null ? "No icon yet" : $"{icon.Name}  ({icon.Id})";
        FormIconHint.Text = _formIconId > 0
            ? "Your choice. Tap to change."
            : icon is null
                ? "Type a name and an icon is picked for you"
                : "Picked from the name. Tap to change.";
    }

    private void OnFormNameChanged(object sender, TextChangedEventArgs e)
    {
        if (FormOverlay.IsVisible) PaintFormIcon();
    }

    private void OnFormIconTapped(object sender, TappedEventArgs e) => OpenIconPicker();

    private void OpenIconPicker()
    {
        IconSearch.Text = string.Empty;
        var guess = FormGuess();
        IconGuessLine.Text = guess is null
            ? "No match from the name. Pick one below."
            : $"Best guess from the name: {guess.Name} (outlined below)";

        BuildIconGrid(null);
        _ = SheetOverlay.ShowAsync(IconOverlay, IconPanel, 640);
    }

    private async Task CloseIconPickerAsync()
    {
        IconSearch.Unfocus();
        await SheetOverlay.HideAsync(IconOverlay, IconPanel, 640);
    }

    private void OnIconCloseTapped(object sender, TappedEventArgs e) => _ = CloseIconPickerAsync();

    private void OnIconScrimTapped(object sender, TappedEventArgs e) => _ = CloseIconPickerAsync();

    private async void OnIconSearchChanged(object sender, TextChangedEventArgs e)
    {
        _iconSearchCts?.Cancel();
        var cts = _iconSearchCts = new CancellationTokenSource();

        try { await Task.Delay(180, cts.Token); }
        catch (TaskCanceledException) { return; }

        BuildIconGrid(e.NewTextValue);
    }

    private async Task PickIconAsync(int iconId)
    {
        _formIconId = iconId;
        PaintFormIcon();
        await CloseIconPickerAsync();
    }

    /// <summary>A small icon for a list row: the food's chosen icon or its best guess.</summary>
    private static View RowIcon(FoodItem food)
    {
        var view = new FoodIconView(26) { VerticalOptions = LayoutOptions.Center };
        view.Show(FoodIcons.For(food));
        return view;
    }
}
