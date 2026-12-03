using System.Collections.ObjectModel;
using System.Globalization;
using QCFood.Charts;
using QCFood.Controls;
using QCFood.Data;
using QCFood.Models;
using QCFood.Services;
using QCFood.ViewModels;
using QCFood.Resources.Styles;

namespace QCFood.Pages;

/// <summary>Which metric is ordering the meal rows on the Entry page.</summary>
public enum EntrySortMode
{
    None,
    Energy,
    Protein,
    Fat,
    Carbs
}

public partial class EntryPage : ContentPage, IQueryAttributable
{
    private static readonly Color BarGreen = QcPalette.Good;
    private static readonly Color BarRed = QcPalette.Danger;

    private string? _pendingSheet;

    private readonly TabHost _tabs;

    private readonly LibraryService _library = new();
    private readonly LogService _log = new();
    private readonly TargetService _targets = new();
    private readonly AppSettings _settings = AppSettings.Instance;

    private readonly ProgressBarDrawable _energyBar = new();
    private readonly ProgressBarDrawable _proteinBar = new();

    private CancellationTokenSource? _toastCts;

    private FoodLogEntry? _editEntry;
    private FoodItem? _editFood;
    private bool _editCooked;
    private MealCategory _editMeal;

    private DateTime _viewDate = DateTime.Today;
    private DateTime _calendarMonth = DateTime.Today;

    private DateTime _lastDayChange = DateTime.MinValue;

    private NutritionTotals _totals = NutritionTotals.Zero;
    private DailyTargets _goals = DailyTargets.Empty;

    private readonly Dictionary<DateTime, (List<FoodLogEntry> Entries, NutritionTotals Totals)> _dayCache = new();
    private readonly Dictionary<DateTime, DailyTargets> _goalCache = new();
    private HashSet<int> _liveFoodIds = new();

    public ObservableCollection<MealSection> MealSections { get; } = new();

    public string DayTitle { get; private set; } = "Today";

    /// <summary>
    /// Shrinks the day title when the word is wider than the 126 dp the layout
    /// allows before the reset cross. Measured at 27 dp in Open Sans bold:
    /// Wednesday is 146.7 dp and Tomorrow 132, so both would truncate.
    /// </summary>
    public double DayTitleFontSize { get; private set; } = 27;

    private const double DayTitleWidth = 126;
    private const double DayTitleBaseSize = 27;

    private static readonly Dictionary<string, double> DayTitleWidths = new()
    {
        ["Today"] = 76.67,
        ["Yesterday"] = 124.67,
        ["Tomorrow"] = 132.00,
        ["Monday"] = 100.33,
        ["Tuesday"] = 105.00,
        ["Wednesday"] = 146.67,
        ["Thursday"] = 117.33,
        ["Friday"] = 75.00,
        ["Saturday"] = 111.33,
        ["Sunday"] = 92.33,
    };

    public string DateLine { get; private set; } = string.Empty;
    public string EnergyLine { get; private set; } = string.Empty;
    public string ProteinLine { get; private set; } = string.Empty;

    /// <summary>True while the view date is not today, which shows the reset cross.</summary>
    public bool ShowResetCross { get; private set; }

    /// <summary>Which bar is currently ordering the rows. None means the natural order.</summary>
    public EntrySortMode SortMode { get; private set; } = EntrySortMode.None;

    /// <summary>The day the sort was started from, restored when the sort is cleared.</summary>
    private DateTime _sortOrigin = DateTime.Today;

    public EntryPage()
    {
        InitializeComponent();
        BindingContext = this;
        _tabs = TabHost.Attach(this, "entry");

        EditCookedToggle.SetLabels("Raw", "Cooked");
        EditMealToggle.SetLabels("Breakfast", "Lunch", "Dinner", "Snacks");
        EditCookedToggle.SelectionChanged += (_, i) => { if (i == 1 && _editFood is null) { ApplyEditSegments(); return; } _editCooked = i == 1; RecalcEdit(); };
        EditMealToggle.SelectionChanged += (_, i) => { _editMeal = Meals.All[Math.Clamp(i, 0, 3)]; };

        EnergyBar.Drawable = _energyBar;
        ProteinBar.Drawable = _proteinBar;

        EnergyBar.SizeChanged += (_, _) => EnergyBar.Invalidate();
        ProteinBar.SizeChanged += (_, _) => ProteinBar.Invalidate();

        // Swipe anywhere on the page sideways: previous / next day (D1). Rows have no swipes.
        // Detected in MainActivity (Controls/PageSwipe.cs): the list swallowed MAUI swipes.
    }

    private async void OnPageSwiped(int direction)
    {
        if (_tabs.Create.IsVisible || EditOverlay.IsVisible || CalendarOverlay.IsVisible) return;
        await GoToDayAsync(direction);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        PageSwipe.Swiped -= OnPageSwiped;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        PageSwipe.Swiped -= OnPageSwiped;
        PageSwipe.Swiped += OnPageSwiped;
        if (CrashLog.Take() is { } lastCrash)
        {
            await Microsoft.Maui.ApplicationModel.DataTransfer.Clipboard.Default.SetTextAsync(lastCrash);
            var preview = lastCrash.Length > 600 ? lastCrash.Substring(0, 600) + " ..." : lastCrash;
            await DisplayAlertAsync("Last crash - full text on clipboard", preview, "OK");
        }

        var pending = DateContext.Take();
        if (pending is not null) _viewDate = pending.Value;

        try
        {
            await QcDatabase.Instance.InitializeAsync();

            _liveFoodIds = await _library.GetFoodIdSetAsync();
            await LoadFoodsByIdAsync();

            QCFood.Controls.LayoutProbe.Capture(this);
            await PrefetchAsync();

            await RefreshAsync();

            var toast = InsertContext.TakeToast();
            if (toast is not null) ShowToast(toast);

            await OpenPendingSheetAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Database error", ex.ToString(), "OK");
        }
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _pendingSheet = query.TryGetValue("sheet", out var value)
            ? Uri.UnescapeDataString(value?.ToString() ?? string.Empty)
            : null;
    }

    private async Task OpenPendingSheetAsync()
    {
        var sheet = _pendingSheet;
        _pendingSheet = null;
        if (string.IsNullOrEmpty(sheet)) return;

        switch (sheet)
        {
            case "calendar":
                OnOpenCalendar(this, new TappedEventArgs(null));
                break;

            case "edit":
                var first = MealSections
                    .SelectMany(s => s.Rows)
                    .FirstOrDefault(r => r.FirstEntryId > 0);

                if (first is not null) await OpenEditSheetAsync(first.FirstEntryId);
                break;
        }
    }
    protected override bool OnBackButtonPressed()
    {
        if (_tabs.CloseCreate()) return true;

        if (CalendarOverlay.IsVisible)
        {
            SheetOverlay.HideNow(CalendarOverlay);
            return true;
        }

        if (EditOverlay.IsVisible)
        {
            _ = CloseEditSheetAsync();
            return true;
        }

        // A sort is cleared first, then another day returns to today.
        if (SortMode != EntrySortMode.None)
        {
            _ = ClearSortAsync();
            return true;
        }

        if (_viewDate.Date != DateTime.Today)
        {
            _ = GoToDayAsync(0, DateTime.Today);
            return true;
        }

        // On today, Back leaves the app (PLAN.txt GOING BACK).
#if ANDROID
        Platform.CurrentActivity?.MoveTaskToBack(true);
#endif
        return true;
    }

    // ===================== Cache =====================

    private async Task PrefetchAsync()
    {
        _dayCache.Clear();
        _goalCache.Clear();

        var today = DateTime.Today;
        var start = today.AddDays(-7);

        var entries = await _log.GetRangeEntriesAsync(start, 8);
        var goals = await _targets.GetRangeAsync(start, 8);

        for (var i = 0; i <= 7; i++)
        {
            var day = start.AddDays(i);
            var list = entries.TryGetValue(day, out var found) ? found : new List<FoodLogEntry>();

            var totals = NutritionTotals.Zero;
            foreach (var entry in list)
                totals += new NutritionTotals(
                    entry.CalculatedKj, entry.CalculatedProtein, entry.CalculatedFat, entry.CalculatedCarbs);

            _dayCache[day] = (list, totals);
            _goalCache[day] = goals.TryGetValue(day, out var goal) ? goal : DailyTargets.Empty;
        }
    }

    private async Task<(List<FoodLogEntry> Entries, NutritionTotals Totals)> GetDayAsync(DateTime day)
    {
        if (_dayCache.TryGetValue(day.Date, out var cached)) return cached;

        var entries = await _log.GetDayEntriesAsync(day);
        var totals = await _log.GetDayTotalsAsync(day);

        var bundle = (entries, totals);
        _dayCache[day.Date] = bundle;

        return bundle;
    }

    private async Task<DailyTargets> GetGoalsAsync(DateTime day)
    {
        if (_goalCache.TryGetValue(day.Date, out var cached)) return cached;

        var goals = await _targets.GetForDayAsync(day);
        _goalCache[day.Date] = goals;

        return goals;
    }

    private void Invalidate(DateTime day)
    {
        _dayCache.Remove(day.Date);
        _goalCache.Remove(day.Date);
    }

    // ===================== Render =====================

    private async Task RefreshAsync()
    {
        var today = DateTime.Today;
        var isToday = _viewDate.Date == today;

        var (entries, totals) = await GetDayAsync(_viewDate);
        var goals = await GetGoalsAsync(_viewDate);

        _totals = totals;
        _goals = goals;

        BuildMealSections(entries, isToday);

        DayTitle = isToday
            ? "Today"
            : _viewDate.Date == today.AddDays(-1)
                ? "Yesterday"
                : _viewDate.Date == today.AddDays(1)
                    ? "Tomorrow"
                    : _viewDate.ToString("dddd");

        // Shrink rather than truncate: the cross starts at x 145, so the title has
        // 126 dp and "Wednesday" needs 146.7 at full size.
        DayTitleFontSize = DayTitleWidths.TryGetValue(DayTitle, out var inkWidth) && inkWidth > DayTitleWidth
            ? Math.Floor(DayTitleBaseSize * DayTitleWidth / inkWidth * 10) / 10
            : DayTitleBaseSize;

        DateLine = _viewDate.ToString("ddd d MMM yyyy");

        // The cross clears a sort first and only then returns to today, so it has to be
        // reachable while a sort is on even when the day itself is today.
        ShowResetCross = !isToday || SortMode != EntrySortMode.None;

        EnergyLine = goals.EnergyKj > 0
            ? $"{totals.Kj:N0} / {goals.EnergyKj:N0} kJ"
            : $"{totals.Kj:N0} kJ";

        ProteinLine = goals.ProteinG > 0
            ? $"{totals.Protein:N0} / {goals.ProteinG:N0} g protein"
            : $"{totals.Protein:N0} g protein";

        var hasKey = await _settings.HasAiKeyAsync();
        Fab.BackgroundColor = hasKey
            ? QcPalette.Accent
            : QcPalette.Disabled;

        OnPropertyChanged(nameof(DayTitle));
        OnPropertyChanged(nameof(DayTitleFontSize));
        OnPropertyChanged(nameof(DateLine));
        OnPropertyChanged(nameof(ShowResetCross));
        OnPropertyChanged(nameof(EnergyLine));
        OnPropertyChanged(nameof(ProteinLine));

        PaintBars();
        PaintSummary();

        // One line per redraw for the test scripts (adb logcat | QCFOOD); no effect on screen.
        Console.WriteLine($"QCFOOD today title={DayTitle} date={_viewDate:yyyy-MM-dd} sort={SortMode} " +
            $"cards={MealSections.Count} rows={MealSections.Sum(s => s.Rows.Count)} kj={totals.Kj:0}");
        Console.WriteLine("QCFOOD page entry");
        TestTrace.Positions(this);
    }

    private void PaintBars()
    {
        void Paint(ProgressBarDrawable bar, GraphicsView host, double value, double target)
        {
            if (target <= 0)
            {
                bar.Fraction = 0;
                host.Invalidate();
                return;
            }

            bar.Fraction = Math.Clamp(value / target, 0, 1);
            bar.Fill = value > target ? BarRed : BarGreen;
            host.Invalidate();
        }

        Paint(_energyBar, EnergyBar, _totals.Kj, _goals.EnergyKj);
        Paint(_proteinBar, ProteinBar, _totals.Protein, _goals.ProteinG);
    }

    private void BuildMealSections(List<FoodLogEntry> entries, bool isToday)
    {
        MealSections.Clear();

        // A selected bar collapses the three meal cards into one list ordered by that
        // metric, so the biggest contributors across the whole day are at the top.
        if (SortMode != EntrySortMode.None)
        {
            var n = (int)SortMode - 1;
            var merged = new MealSection
            {
                Meal = _settings.MealFor(DateTime.Now),
                Title = SortTitles[n],
                Icon = 642 + n,
                IsSorted = true,
                AutomationId = "D1.sort",
                TotalsLine = string.Empty,
                CanAddFood = true
            };

            var all = LogRow.BuildGrouped(entries, !isToday, _liveFoodIds, foods: _foodsById, nutrient: n);

            foreach (var row in all.OrderByDescending(r => r.ValueFor(n)))
                merged.Rows.Add(row);

            MealSections.Add(merged);
            return;
        }

        var order = Meals.All;

        // Yesterday's meals, so an empty meal can offer "copy yesterday's".
        var yesterday = _dayCache.TryGetValue(_viewDate.Date.AddDays(-1), out var prev)
            ? prev.Entries
            : new List<FoodLogEntry>();

        foreach (var meal in order)
        {
            var mealEntries = entries.Where(x => x.MealCategory == meal).ToList();

            var kj = mealEntries.Sum(x => x.CalculatedKj);
            var protein = mealEntries.Sum(x => x.CalculatedProtein);

            var section = new MealSection
            {
                Meal = meal,
                Title = meal.ToString(),
                Icon = Meals.Icon(meal),
                AutomationId = $"D1.{10 + (int)meal * 10}",
                TotalsLine = $"{kj:N0} kJ \u00B7 {protein:0.#} g protein",
                CanAddFood = true,
                IsEmpty = mealEntries.Count == 0,
                CanCopyYesterday = mealEntries.Count == 0 && yesterday.Any(x => x.MealCategory == meal)
            };

            foreach (var row in LogRow.BuildGrouped(mealEntries, !isToday, _liveFoodIds, foods: _foodsById))
                section.Rows.Add(row);

            MealSections.Add(section);
        }
    }

    private static readonly string[] SortTitles = { "Energy (kJ)", "Protein (g)", "Fat (g)", "Carbs (g)" };

    // ===================== Sorting =====================

    private async void OnEnergyBarTapped(object sender, TappedEventArgs e) =>
        await SetSortAsync(EntrySortMode.Energy);

    private async void OnProteinBarTapped(object sender, TappedEventArgs e) =>
        await SetSortAsync(EntrySortMode.Protein);

    /// <summary>Tap a nutrient icon: sort by it; the same icon again leaves the sort.</summary>
    private async Task SetSortAsync(EntrySortMode mode)
    {
        if (SortMode == mode)
        {
            await ClearSortAsync();
            return;
        }

        if (SortMode == EntrySortMode.None) _sortOrigin = _viewDate.Date;

        SortMode = mode;
        await RefreshAsync();
    }

    private async Task ClearSortAsync()
    {
        SortMode = EntrySortMode.None;
        await RefreshAsync();
    }

    private async void OnResetCrossTapped(object sender, TappedEventArgs e)
    {
        // The cross clears a sort first, then falls back to returning to today.
        if (SortMode != EntrySortMode.None)
        {
            SortMode = EntrySortMode.None;
            _viewDate = _sortOrigin;
            await RefreshAsync();
            return;
        }

        await GoToDayAsync(0, DateTime.Today);
    }

    // ===================== Day navigation =====================

    private bool AcceptDayChange()
    {
        var now = DateTime.UtcNow;

        if ((now - _lastDayChange).TotalMilliseconds < 200) return false;

        _lastDayChange = now;
        return true;
    }

    private async void OnPrevDayTapped(object sender, TappedEventArgs e) => await GoToDayAsync(-1);

    private async void OnNextDayTapped(object sender, TappedEventArgs e) => await GoToDayAsync(1);

    // The chevrons get the same press feedback as the tab bar, sized to the tap circle.
    private void OnChevronPressed(object sender, PointerEventArgs e)
    {
        if (sender is Border { Content: Grid { Children: var children } })
            foreach (var child in children)
                if (child is Border halo) halo.Opacity = 1;
    }

    private void OnChevronReleased(object sender, PointerEventArgs e)
    {
        if (sender is Border { Content: Grid { Children: var children } })
            foreach (var child in children)
                if (child is Border halo) halo.Opacity = 0;
    }

    private async void OnSwipePreviousDay(object sender, SwipedEventArgs e) => await GoToDayAsync(-1);

    private async void OnSwipeNextDay(object sender, SwipedEventArgs e) => await GoToDayAsync(1);

    private async Task GoToDayAsync(int offset, DateTime? absolute = null)
    {
        if (!AcceptDayChange()) return;

        var target = absolute ?? _viewDate.AddDays(offset);

        if (target.Date == _viewDate.Date) return;

        var forward = target.Date > _viewDate.Date;
        _viewDate = target.Date;
        SortMode = EntrySortMode.None;

        // Slide a little in the direction of travel, so the change of day is felt.
        if (!QcTabBar.AnimationsOff())
        {
            PageContent.TranslationX = forward ? 40 : -40;
            PageContent.Opacity = 0.4;
            _ = PageContent.TranslateToAsync(0, 0, 180, Easing.CubicOut);
            _ = PageContent.FadeToAsync(1, 180);
        }

        await RefreshAsync();
    }

    // ===================== Calendar =====================

    private async void OnOpenCalendar(object sender, TappedEventArgs e)
    {
        _calendarMonth = new DateTime(_viewDate.Year, _viewDate.Month, 1);

        // Card first, then fill it: opening should feel instant.
        _ = SheetOverlay.ShowAsync(CalendarOverlay, CalendarPanel, 40);

        await RenderCalendarAsync();
    }

    private async void OnPrevMonth(object sender, TappedEventArgs e)
    {
        _calendarMonth = _calendarMonth.AddMonths(-1);
        await RenderCalendarAsync();
    }

    private async void OnNextMonth(object sender, TappedEventArgs e)
    {
        _calendarMonth = _calendarMonth.AddMonths(1);
        await RenderCalendarAsync();
    }

    private void OnCalendarCloseClicked(object sender, EventArgs e)
    {
        _ = SheetOverlay.HideAsync(CalendarOverlay, CalendarPanel, 40);
    }

    private async void OnCalendarTodayClicked(object sender, EventArgs e)
    {
        SheetOverlay.HideNow(CalendarOverlay);

        if (_viewDate.Date == DateTime.Today) return;

        _viewDate = DateTime.Today;
        await RefreshAsync();
    }

    private async Task RenderCalendarAsync()
    {
        CalendarMonthLabel.Text = _calendarMonth.ToString("MMMM yyyy");

        await CalendarBuilder.BuildAsync(
            CalendarGrid,
            _calendarMonth,
            _log,
            _targets,
            _settings.WeekStart,
            _viewDate,
            DateTime.Today,
            OnCalendarDayPicked);
    }

    private async void OnCalendarDayPicked(DateTime date)
    {
        SheetOverlay.HideNow(CalendarOverlay);

        _viewDate = date.Date;
        await RefreshAsync();
    }

    // ===================== Row actions =====================

    private async void OnAddFoodTapped(object sender, TappedEventArgs e)
    {
        if (sender is not BindableObject { BindingContext: MealSection section })
            return;

        // While sorted the + stays and adds to the meal for the time of day.
        InsertContext.Set(section.Meal, _viewDate);
        await Shell.Current.GoToAsync("//library");
    }

    private async void OnFabTapped(object sender, TappedEventArgs e)
    {
        await DisplayAlertAsync(
            "Assistant",
            "Hands-free voice logging ships with the Assistant delivery, along with AI key setup.",
            "OK");
    }

    // ===================== Toast =====================

    private async void ShowToast(string message)
    {
        ToastLabel.Text = message;
        ToastBar.IsVisible = true;

        _toastCts?.Cancel();
        _toastCts?.Dispose();
        _toastCts = new CancellationTokenSource();
        var token = _toastCts.Token;

        try
        {
            await Task.Delay(4000, token);
            ToastBar.IsVisible = false;
        }
        catch (OperationCanceledException)
        {
        }
    }

    // ===================== Log rows =====================

    private async void OnLogRowTapped(object sender, TappedEventArgs e)
    {
        if (sender is not BindableObject { BindingContext: LogRow row })
            return;

        if (row.IsDetached)
        {
            await OpenEditSheetAsync(row.Entries[0].Id);
            return;
        }

        if (row.Entries.Count == 1)
        {
            await OpenEditSheetAsync(row.Entries[0].Id);
            return;
        }

        await OpenGroupedPickerAsync(row);
    }

    private async Task OpenGroupedPickerAsync(LogRow row)
    {
        var unit = row.Entries[0].MeasuredInMl ? "ml" : "g";

        var options = row.Entries
            .Select(x => $"{x.Timestamp:h:mm tt} · {x.ConsumedGrams:0} {unit} · {x.CalculatedKj:N0} kJ")
            .ToArray();

        var pick = await DisplayActionSheetAsync(
            $"{row.Name} · {row.Entries.Count} entries",
            "Cancel",
            "Delete all",
            options);

        if (pick is null || pick == "Cancel") return;

        if (pick == "Delete all")
        {
            try
            {
                var gone = row.Entries.ToList();
                foreach (var entry in gone)
                    await _log.DeleteEntryAsync(entry.Id);

                Invalidate(_viewDate);
                await RefreshAsync();
                _tabs.Undo.Show($"Deleted {gone.Count}", () => RestoreEntriesAsync(gone));
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Could not delete", ex.Message, "OK");
            }

            return;
        }

        var at = Array.IndexOf(options, pick);
        if (at < 0 || at >= row.Entries.Count) return;

        await OpenEditSheetAsync(row.Entries[at].Id);
    }

    // ===================== Edit =====================

    private async Task OpenEditSheetAsync(int entryId)
    {
        var entry = await _log.GetEntryAsync(entryId);
        if (entry is null) return;

        _editEntry = entry;
        _editFood = entry.FoodItemId is int foodId
            ? await _library.GetFoodAsync(foodId)
            : null;

        _editCooked = entry.IsCooked;
        _editMeal = entry.MealCategory;

        EditName.Text = entry.SnapshotName;

        var servings = entry.Quantity <= 0 ? 1 : entry.Quantity;
        var unit = entry.MeasuredInMl ? "ml" : "g";

        EditAmountLabel.Text = $"Amount per serving ({unit})";
        EditGramsEntry.Text = (entry.ConsumedGrams / servings).ToString("0.##");
        EditQtyEntry.Text = servings.ToString("0.##");

        var detached = _editFood is null;

        var canCook = !detached && _editFood!.CookedFactor > 1.001;

        EditCookedGroup.IsVisible = canCook;

        if (!canCook) _editCooked = false;

        EditMealLabel.IsVisible = !detached;
        EditMealGrid.IsVisible = !detached;
        EditGramsEntry.IsEnabled = !detached;
        EditQtyEntry.IsEnabled = !detached;
        EditSaveButton.IsVisible = !detached;
        EditReadOnlyHint.IsVisible = detached;

        EditMeta.Text = detached
            ? "Source ingredient was deleted - amounts scale proportionally."
            : $"{_editFood!.EnergyKj:0} kJ per 100 {unit}";

        ApplyEditSegments();

        EditOverlay.IsVisible = true;
        await SheetOverlay.ShowAsync(EditOverlay, EditPanel, 760);

        RecalcEdit();
    }

    private async Task CloseEditSheetAsync()
    {
        await SheetOverlay.HideAsync(EditOverlay, EditPanel, 760);
        _editEntry = null;
        _editFood = null;
    }

    private void OnEditGramsChanged(object sender, TextChangedEventArgs e) => RecalcEdit();

    private void ApplyEditSegments()
    {
        EditCookedToggle.SelectedIndex = _editCooked ? 1 : 0;

        EditMealToggle.SelectedIndex = (int)_editMeal;
    }


    private static double ParseNumber(string? text)
    {
        var clean = text?.Trim().Replace(',', '.') ?? string.Empty;

        if (!double.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out var value))
            return 0;

        return value < 0 ? 0 : value;
    }

    private double EditTotalAmount() =>
        ParseNumber(EditGramsEntry.Text) * Math.Max(ParseNumber(EditQtyEntry.Text), 0.01);

    private NutritionTotals EditTotals()
    {
        if (_editEntry is null) return NutritionTotals.Zero;

        var total = EditTotalAmount();

        if (_editFood is { } food)
            return food.NutritionFor(total, _editCooked);

        var oldTotal = Math.Max(_editEntry.ConsumedGrams, 0.0001);
        var ratio = total / oldTotal;

        return new NutritionTotals(
            _editEntry.CalculatedKj * ratio,
            _editEntry.CalculatedProtein * ratio,
            _editEntry.CalculatedFat * ratio,
            _editEntry.CalculatedCarbs * ratio);
    }

    private void RecalcEdit()
    {
        if (_editEntry is null) return;

        var totals = EditTotals();

        EditKjValue.Text = $"{totals.Kj:N0} kJ";
        EditProteinValue.Text = $"{totals.Protein:0.#} g";
        EditFatValue.Text = $"{totals.Fat:0.#} g";
        EditCarbsValue.Text = $"{totals.Carbs:0.#} g";
    }

    private async void OnEditSaveClicked(object sender, EventArgs e)
    {
        if (_editEntry is null) return;

        var total = EditTotalAmount();

        if (total <= 0)
        {
            await DisplayAlertAsync("Check the amount", "Enter an amount above zero.", "OK");
            return;
        }

        try
        {
            var totals = EditTotals();

            _editEntry.ConsumedGrams = total;
            _editEntry.Quantity = Math.Max(ParseNumber(EditQtyEntry.Text), 0.01);
            _editEntry.IsCooked = _editFood is not null && _editCooked;
            _editEntry.MealCategory = _editMeal;
            _editEntry.CalculatedKj = totals.Kj;
            _editEntry.CalculatedProtein = totals.Protein;
            _editEntry.CalculatedFat = totals.Fat;
            _editEntry.CalculatedCarbs = totals.Carbs;

            await _log.UpdateEntryAsync(_editEntry);

            var name = _editEntry.SnapshotName;

            Invalidate(_viewDate);

            await CloseEditSheetAsync();
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Could not save", ex.Message, "OK");
        }
    }

    private async void OnEditDeleteClicked(object sender, EventArgs e)
    {
        if (_editEntry is null) return;

        var name = _editEntry.SnapshotName;


        try
        {
            var gone = _editEntry;
            await _log.DeleteEntryAsync(gone.Id);

            Invalidate(_viewDate);

            await CloseEditSheetAsync();
            await RefreshAsync();
            _tabs.Undo.Show($"Deleted {name}", () => RestoreEntriesAsync(new[] { gone }));
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Could not delete", ex.Message, "OK");
        }
    }
}
