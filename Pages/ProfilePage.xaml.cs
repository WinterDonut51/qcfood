using System.ComponentModel;
using System.Globalization;
using QCFood.Controls;
using QCFood.Data;
using QCFood.Services;

namespace QCFood.Pages;

public partial class ProfilePage : ContentPage
{
    private static readonly TimeSpan DefaultBreakfast = new(9, 59, 0);
    private static readonly TimeSpan DefaultLunch = new(14, 29, 0);
    private static readonly TimeSpan DefaultDinner = new(23, 59, 0);

    private readonly AppSettings _settings = AppSettings.Instance;
    private readonly TargetService _targets = new();
    private readonly LogService _log = new();

    private readonly QCFood.Controls.TabHost _tabs;

    private bool _loading;
    private CancellationTokenSource? _rejectCts;

    public ProfilePage()
    {
        InitializeComponent();
        _tabs = TabHost.Attach(this, "profile");

        BreakfastPicker.PropertyChanged += OnTimePickerChanged;
        LunchPicker.PropertyChanged += OnTimePickerChanged;
        DinnerPicker.PropertyChanged += OnTimePickerChanged;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await QcDatabase.Instance.InitializeAsync();
        Load();
        TestTrace.Page(this, "profile");

        await _targets.SaveTodayAsync();
    }

        private async void OnOpenIcons(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("icon-gallery");
    }
protected override bool OnBackButtonPressed()
    {
        if (_tabs.CloseCreate()) return true;
        _ = Shell.Current.GoToAsync("//entry");
        return true;
    }

    // Test support: controls move when the page scrolls, so log where they are now.
    private CancellationTokenSource? _scrollCts;

    private async void OnScrolled(object? sender, ScrolledEventArgs e)
    {
        _scrollCts?.Cancel();
        var cts = _scrollCts = new CancellationTokenSource();
        try { await Task.Delay(250, cts.Token); } catch (TaskCanceledException) { return; }
        TestTrace.Positions(this, 0);
    }

    private void Load()
    {
        _loading = true;

        TargetEnergy.Text = Format(_settings.EnergyTargetKj);
        TargetProtein.Text = Format(_settings.ProteinTargetG);
        TargetFat.Text = Format(_settings.FatTargetG);
        TargetCarbs.Text = Format(_settings.CarbsTargetG);

        WeekStartPicker.SelectedIndex = _settings.WeekStart == DayOfWeek.Sunday ? 1 : 0;

        BreakfastPicker.Time = _settings.BreakfastEnd;
        LunchPicker.Time = _settings.LunchEnd;
        DinnerPicker.Time = _settings.DinnerEnd;

        _loading = false;
    }

    private static string Format(double value) => value > 0 ? value.ToString("0.##") : string.Empty;

    private static double Parse(string? text)
    {
        var clean = text?.Trim().Replace(',', '.') ?? string.Empty;

        if (!double.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out var value))
            return 0;

        return value < 0 ? 0 : value;
    }

    // ===================== Targets =====================

    private async void OnTargetChanged(object sender, FocusEventArgs e) => await SaveTargetsAsync();

    private async void OnTargetCompleted(object sender, EventArgs e) => await SaveTargetsAsync();

    private async Task SaveTargetsAsync()
    {
        if (_loading) return;

        _settings.EnergyTargetKj = Parse(TargetEnergy.Text);
        _settings.ProteinTargetG = Parse(TargetProtein.Text);
        _settings.FatTargetG = Parse(TargetFat.Text);
        _settings.CarbsTargetG = Parse(TargetCarbs.Text);

        await _targets.SaveTodayAsync();
    }

    // ===================== Week start =====================

    private void OnWeekStartChanged(object sender, EventArgs e)
    {
        if (_loading) return;

        _settings.WeekStart = WeekStartPicker.SelectedIndex == 1
            ? DayOfWeek.Sunday
            : DayOfWeek.Monday;
    }

    // ===================== Meal windows =====================

    private void OnTimePickerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_loading) return;
        if (e.PropertyName != TimePicker.TimeProperty.PropertyName) return;

        SaveMealWindows();
    }

    private void SaveMealWindows()
    {
        var breakfast = BreakfastPicker.Time ?? DefaultBreakfast;
        var lunch = LunchPicker.Time ?? DefaultLunch;
        var dinner = DinnerPicker.Time ?? DefaultDinner;

        if (lunch <= breakfast || dinner <= lunch)
        {
            Load();
            ShowRejection("Meal windows must increase: breakfast, then lunch, then dinner.");
            return;
        }

        _settings.BreakfastEnd = breakfast;
        _settings.LunchEnd = lunch;
        _settings.DinnerEnd = dinner;

        RejectLabel.IsVisible = false;
    }

    private async void ShowRejection(string message)
    {
        RejectLabel.Text = message;
        RejectLabel.IsVisible = true;

        _rejectCts?.Cancel();
        _rejectCts?.Dispose();
        _rejectCts = new CancellationTokenSource();
        var token = _rejectCts.Token;

        try
        {
            await Task.Delay(4000, token);
            RejectLabel.IsVisible = false;
        }
        catch (OperationCanceledException)
        {
        }
    }

    // ===================== Demo data =====================

    private async void OnRemoveDemoClicked(object sender, EventArgs e)
    {
        var confirmed = await DisplayAlertAsync(
            "Remove sample data?",
            "Deletes the seeded sample entries and sample goals. Your own logs are untouched.",
            "Remove", "Cancel");

        if (!confirmed) return;

        try
        {
            var entries = await _log.DeleteDemoEntriesAsync();
            var goals = await _targets.DeleteDemoTargetsAsync();

            await DisplayAlertAsync("Removed",
                $"{entries} sample entr{(entries == 1 ? "y" : "ies")} and " +
                $"{goals} sample goal{(goals == 1 ? "" : "s")} deleted.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Could not remove", ex.Message, "OK");
        }
    }
}