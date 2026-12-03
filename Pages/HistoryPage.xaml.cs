using QCFood.Charts;
using QCFood.Controls;
using QCFood.Models;
using QCFood.Services;
using QCFood.Resources.Styles;

namespace QCFood.Pages;

public partial class HistoryPage : ContentPage, IQueryAttributable
{
    private const int CacheDays = 60;
    private const double TapTolerance = 12;
    private const int SnapSteps = 7;
    private const double ScrollDismissThreshold = 24;

    private string? _pendingSheet;

    private readonly TabHost _tabs;

    /// <summary>
    /// Survives the trip to Entry and back, so the bubble you were looking at
    /// reopens on the same day instead of vanishing.
    /// </summary>
    private static int _pendingSelect = -1;

    private readonly LogService _log = new();
    private readonly TargetService _targets = new();
    private readonly AppSettings _settings = AppSettings.Instance;

    private readonly WeekBarChartDrawable _energy =
        new() { BarColor = Color.FromArgb("#6D4AFF"), Unit = "kJ" };

    private readonly WeekBarChartDrawable _protein =
        new() { BarColor = Color.FromArgb("#12B76A"), Unit = "g" };

    private readonly WeekBarChartDrawable _fat =
        new() { BarColor = Color.FromArgb("#C77700"), Unit = "g" };

    private readonly WeekBarChartDrawable _carbs =
        new() { BarColor = Color.FromArgb("#7B61D3"), Unit = "g" };

    private WeekBarChartDrawable[] Charts => new[] { _energy, _protein, _fat, _carbs };

    private DateTime _rangeStart = DateTime.Today.AddDays(-6);
    private DateTime _calendarMonth = DateTime.Today;

    // What the calendar grid currently reflects. If all three still match,
    // rebuilding it would produce an identical result, so it is skipped.
    private DateTime _builtMonth = DateTime.MinValue;
    private DateTime _builtRange = DateTime.MinValue;
    private int _builtVersion = -1;

    private Dictionary<DateTime, NutritionTotals> _totals = new();
    private Dictionary<DateTime, DailyTargets> _goals = new();
    private readonly Dictionary<DateTime, (Dictionary<DateTime, NutritionTotals> T, Dictionary<DateTime, DailyTargets> G)> _monthCache = new();

    private bool _dragging;
    private bool _snapping;
    private double _lastX;
    private double _dragDistance;
    private double _travel;
    private double _lastScrollY;
    private float _tapX;
    private float _tapY;

    private int _selectedIndex = -1;
    private long _lastSelectTicks;
    private bool _initialised;
    private bool _resetting;

    public string RangeLine { get; private set; } = string.Empty;
    public string RelativeLine { get; private set; } = string.Empty;
    public string EnergyAverage { get; private set; } = string.Empty;
    public string ProteinAverage { get; private set; } = string.Empty;
    public string FatAverage { get; private set; } = string.Empty;
    public string CarbsAverage { get; private set; } = string.Empty;

    /// <summary>False on the latest window, because no later day exists yet.</summary>
    public bool CanGoForward => CanShift(1);

    public HistoryPage()
    {
        InitializeComponent();
        BindingContext = this;
        _tabs = TabHost.Attach(this, "history");

        EnergyChart.Drawable = _energy;
        ProteinChart.Drawable = _protein;
        FatChart.Drawable = _fat;
        CarbsChart.Drawable = _carbs;

        var dismiss = new TapGestureRecognizer();
        dismiss.Tapped += (_, _) =>
        {
            if (Environment.TickCount64 - _lastSelectTicks > 300) ClearSelection();
        };

        PageContent.GestureRecognizers.Add(dismiss);
    }

    private WeekBarChartDrawable? DrawableFor(GraphicsView view)
    {
        if (view == EnergyChart) return _energy;
        if (view == ProteinChart) return _protein;
        if (view == FatChart) return _fat;
        if (view == CarbsChart) return _carbs;

        return null;
    }

    private async Task OpenSelectedDayAsync()
    {
        var day = _selectedIndex >= 0 ? _rangeStart.AddDays(_selectedIndex) : _rangeStart.AddDays(6);

        _pendingSelect = _selectedIndex;
        DateContext.Set(day);

        await Shell.Current.GoToAsync("//entry");
    }

    // ===================== Lifecycle =====================

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!_initialised)
        {
            _rangeStart = DateTime.Today.AddDays(-6);
            _initialised = true;
        }

        await LoadAsync();

        TestTrace.Page(this, "history");

        if (_pendingSelect >= 0)
        {
            SetSelection(_pendingSelect);
            _pendingSelect = -1;
        }

        // Built after the first frame, so the charts appear immediately
        // instead of waiting on roughly 35 calendar views.
        Dispatcher.Dispatch(() => { _ = PreloadCalendarAsync(); });

        if (_pendingSheet == "calendar")
        {
            _pendingSheet = null;
            OnOpenCalendar(this, new TappedEventArgs(null));
        }
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _pendingSheet = query.TryGetValue("sheet", out var value)
            ? Uri.UnescapeDataString(value?.ToString() ?? string.Empty)
            : null;
    }

    protected override bool OnBackButtonPressed()
    {
        if (_tabs.CloseCreate()) return true;

        if (CalendarOverlay.IsVisible)
        {
            SheetOverlay.HideNow(CalendarOverlay);
            return true;
        }

        if (_selectedIndex >= 0)
        {
            ClearSelection();
            return true;
        }

        // An earlier window returns to the latest one first (Rev165 test H1.7: the old
        // "!CanGoForward ||" was true on the latest window, so Back never left History).
        if (_rangeStart.Date != DateTime.Today.AddDays(-6).Date)
        {
            _ = ResetToTodayAsync();
            return true;
        }

        _ = Shell.Current.GoToAsync("//entry");
        return true;
    }

    private void OnPageScrolled(object sender, ScrolledEventArgs e)
    {
        if (_dragging || _snapping) return;

        var moved = Math.Abs(e.ScrollY - _lastScrollY);
        _lastScrollY = e.ScrollY;

        if (_selectedIndex >= 0 && moved > ScrollDismissThreshold)
        {
            ClearSelection();
        }
    }

    private async Task ResetToTodayAsync()
    {
        if (_resetting) return;

        _resetting = true;

        try
        {
            await PageContent.FadeToAsync(0, 130, Easing.CubicIn);

            ClearSelection();
            _rangeStart = DateTime.Today.AddDays(-6);
            SetOffset(0);
            ApplyWindow();

            await PageContent.FadeToAsync(1, 170, Easing.CubicOut);
        }
        finally
        {
            _resetting = false;
        }
    }

    // ===================== Data =====================

    private async Task LoadAsync()
    {
        var start = DateTime.Today.AddDays(-(CacheDays - 1));

        _totals = await _log.GetRangeTotalsAsync(start, CacheDays);
        _goals = await _targets.GetRangeAsync(start, CacheDays);

        ApplyWindow(keepSelection: true);
    }

    private async Task<(Dictionary<DateTime, NutritionTotals> T, Dictionary<DateTime, DailyTargets> G)>
        MonthDataAsync(DateTime monthStart)
    {
        if (_monthCache.TryGetValue(monthStart, out var cached)) return cached;

        var dayCount = DateTime.DaysInMonth(monthStart.Year, monthStart.Month);

        var totals = await _log.GetRangeTotalsAsync(monthStart, dayCount);
        var goals = await _targets.GetRangeAsync(monthStart, dayCount);

        var bundle = (totals, goals);
        _monthCache[monthStart] = bundle;

        return bundle;
    }

    /// <summary>
    /// Rebuilds the calendar only when something it shows has actually changed.
    /// The highlight follows _rangeStart, so a day shift also counts as a change.
    /// </summary>
    private async Task PreloadCalendarAsync()
    {
        try
        {
            var month = new DateTime(_rangeStart.Year, _rangeStart.Month, 1);

            if (_builtMonth == month &&
                _builtRange == _rangeStart.Date &&
                _builtVersion == DataStore.Version)
            {
                return;
            }

            var current = await MonthDataAsync(month);

            _ = await MonthDataAsync(month.AddMonths(-1));
            _ = await MonthDataAsync(month.AddMonths(1));

            BuildCalendar(month, current);
        }
        catch
        {
        }
    }

    private void BuildCalendar(
        DateTime monthStart,
        (Dictionary<DateTime, NutritionTotals> T, Dictionary<DateTime, DailyTargets> G) data)
    {
        CalendarMonthLabel.Text = monthStart.ToString("MMMM yyyy");

        CalendarBuilder.Build(
            CalendarGrid,
            monthStart,
            data.T,
            data.G,
            _settings.WeekStart,
            _rangeStart,
            DateTime.Today,
            OnCalendarDayPicked);

        _builtMonth = monthStart;
        _builtRange = _rangeStart.Date;
        _builtVersion = DataStore.Version;
    }

    private NutritionTotals TotalsFor(DateTime day) =>
        _totals.TryGetValue(day.Date, out var t) ? t : NutritionTotals.Zero;

    private DailyTargets GoalsFor(DateTime day) =>
        _goals.TryGetValue(day.Date, out var g) ? g : DailyTargets.Empty;

    private void ApplyWindow(bool silent = false, bool keepSelection = false)
    {
        void Fill(WeekBarChartDrawable chart,
            Func<NutritionTotals, double> valueOf,
            Func<DailyTargets, double> goalOf)
        {
            var back = _rangeStart.AddDays(-1);

            chart.BackValue = valueOf(TotalsFor(back));
            chart.BackTarget = goalOf(GoalsFor(back));
            chart.BackLetter = back.ToString("ddd")[..1];
            chart.BackNumber = back.Day.ToString();

            var days = Enumerable.Range(0, 7).Select(i => _rangeStart.AddDays(i)).ToList();

            chart.Values = days.Select(d => valueOf(TotalsFor(d))).ToArray();
            chart.Targets = days.Select(d => goalOf(GoalsFor(d))).ToArray();
            chart.DayLetters = days.Select(d => d.ToString("ddd")[..1]).ToArray();
            chart.DayNumbers = days.Select(d => d.Day.ToString()).ToArray();

            var fwd = _rangeStart.AddDays(7);
            var allowForward = fwd.Date <= DateTime.Today;

            chart.ForwardValue = allowForward ? valueOf(TotalsFor(fwd)) : 0;
            chart.ForwardTarget = allowForward ? goalOf(GoalsFor(fwd)) : 0;
            chart.ForwardLetter = allowForward ? fwd.ToString("ddd")[..1] : string.Empty;
            chart.ForwardNumber = allowForward ? fwd.Day.ToString() : string.Empty;

            if (!keepSelection) chart.SelectedIndex = -1;
        }

        Fill(_energy, t => t.Kj, g => g.EnergyKj);
        Fill(_protein, t => t.Protein, g => g.ProteinG);
        Fill(_fat, t => t.Fat, g => g.FatG);
        Fill(_carbs, t => t.Carbs, g => g.CarbsG);

        if (!keepSelection) _selectedIndex = -1;

        if (silent)
        {
            InvalidateAll();
            return;
        }

        RefreshHeaderTexts();
        InvalidateAll();
    }

    private void RefreshHeaderTexts()
    {
        RangeLine = RangeText(_rangeStart);
        RelativeLine = RelativeText(_rangeStart);

        EnergyAverage = AverageText(t => t.Kj, "kJ");
        ProteinAverage = AverageText(t => t.Protein, "g");
        FatAverage = AverageText(t => t.Fat, "g");
        CarbsAverage = AverageText(t => t.Carbs, "g");

        OnPropertyChanged(nameof(RangeLine));
        OnPropertyChanged(nameof(RelativeLine));
        OnPropertyChanged(nameof(EnergyAverage));
        OnPropertyChanged(nameof(ProteinAverage));
        OnPropertyChanged(nameof(FatAverage));
        OnPropertyChanged(nameof(CarbsAverage));
        OnPropertyChanged(nameof(CanGoForward));
        Console.WriteLine($"QCFOOD history start={_rangeStart:yyyy-MM-dd} rel={RelativeLine}"); // read by tools\uitest.ps1
    }

    private string AverageText(Func<NutritionTotals, double> valueOf, string unit)
    {
        var sum = 0.0;
        var counted = 0;

        for (var i = 0; i < 7; i++)
        {
            var value = valueOf(TotalsFor(_rangeStart.AddDays(i)));

            if (value > 0) { sum += value; counted++; }
        }

        if (counted == 0) return $"Daily Average \u2013 {unit}";

        var average = Math.Round(sum / counted, MidpointRounding.AwayFromZero);

        return $"Daily Average {average.ToString("N0", System.Globalization.CultureInfo.CurrentCulture)} {unit}";
    }

    private static string RangeText(DateTime start)
    {
        var end = start.AddDays(6);

        return start.Month == end.Month
            ? $"{start:ddd d} \u2013 {end:ddd d MMM}"
            : $"{start:ddd d MMM} \u2013 {end:ddd d MMM}";
    }

    private static string RelativeText(DateTime start)
    {
        var back = (DateTime.Today - start.AddDays(6)).Days;

        return back switch
        {
            <= 0 => "Latest 7 days",
            1 => "1 day earlier",
            _ => $"{back} days earlier"
        };
    }

    private void InvalidateAll()
    {
        EnergyChart.Invalidate();
        ProteinChart.Invalidate();
        FatChart.Invalidate();
        CarbsChart.Invalidate();
    }

    private void SetOffset(double offset)
    {
        foreach (var chart in Charts) chart.Offset = offset;

        InvalidateAll();
    }

    private void SetSelection(int index)
    {
        _selectedIndex = index;
        _lastSelectTicks = Environment.TickCount64;
        Console.WriteLine($"QCFOOD history select={index}"); // read by tools\uitest.ps1

        foreach (var chart in Charts) chart.SelectedIndex = index;

        InvalidateAll();
    }

    private void ClearSelection()
    {
        if (_selectedIndex < 0) return;

        _selectedIndex = -1;
        Console.WriteLine("QCFOOD history select=-1"); // read by tools\uitest.ps1

        foreach (var chart in Charts) chart.SelectedIndex = -1;

        InvalidateAll();
    }

    private double SlotWidth()
    {
        var width = EnergyChart.Width;

        if (width <= 40) width = Width - 52;

        return width > 0 ? width / 7.0 : 45;
    }

    private bool CanShift(int days) =>
        _rangeStart.AddDays(days).AddDays(6).Date <= DateTime.Today;

    private void OnPreviousDay(object sender, TappedEventArgs e)
    {
        if (_snapping || _resetting) return;

        ClearSelection();
        SetOffset(0);
        Shift(-1);
    }

    private void OnNextDay(object sender, TappedEventArgs e)
    {
        if (_snapping || _resetting) return;

        ClearSelection();
        SetOffset(0);
        Shift(1);
    }

    private void Shift(int days)
    {
        if (!CanShift(days)) return;

        ClearSelection();
        _rangeStart = _rangeStart.AddDays(days);
        ApplyWindow();
    }

    // ===================== Chart touch =====================

    private void OnChartStart(object sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0 || _snapping || _resetting) return;

        _dragging = true;
        _lastX = e.Touches[0].X;
        _tapX = e.Touches[0].X;
        _tapY = e.Touches[0].Y;
        _dragDistance = 0;
        _travel = 0;
    }

    private void OnChartDrag(object sender, TouchEventArgs e)
    {
        if (!_dragging || e.Touches.Length == 0) return;

        var slot = SlotWidth();
        if (slot <= 0) return;

        var x = e.Touches[0].X;
        var delta = x - _lastX;

        _lastX = x;
        _dragDistance += delta;
        _travel += Math.Abs(delta);

        if (_travel > TapTolerance) ClearSelection();

        var shifted = false;
        var guard = 0;

        while (_dragDistance >= slot && guard++ < 40)
        {
            if (!CanShift(-1)) { _dragDistance = slot; break; }

            _rangeStart = _rangeStart.AddDays(-1);
            _dragDistance -= slot;
            shifted = true;
        }

        while (_dragDistance <= -slot && guard++ < 40)
        {
            if (!CanShift(1)) { _dragDistance = -slot; break; }

            _rangeStart = _rangeStart.AddDays(1);
            _dragDistance += slot;
            shifted = true;
        }

        if (shifted) ApplyWindow(silent: true);

        SetOffset(Math.Clamp(_dragDistance / slot, -1, 1));
    }

    private async void OnChartEnd(object sender, TouchEventArgs e)
    {
        if (!_dragging) return;

        _dragging = false;

        if (e.Touches.Length > 0)
        {
            _tapX = e.Touches[0].X;
            _tapY = e.Touches[0].Y;
        }

        var slot = SlotWidth();
        var committed = false;

        if (slot > 0)
        {
            if (_dragDistance >= slot / 2 && CanShift(-1))
            {
                _rangeStart = _rangeStart.AddDays(-1);
                _dragDistance -= slot;
                committed = true;
            }
            else if (_dragDistance <= -slot / 2 && CanShift(1))
            {
                _rangeStart = _rangeStart.AddDays(1);
                _dragDistance += slot;
                committed = true;
            }
        }

        if (committed) ApplyWindow(silent: true);

        var leftover = slot > 0 ? Math.Clamp(_dragDistance / slot, -1, 1) : 0;

        await SnapAsync(leftover);

        if (committed) RefreshHeaderTexts();

        if (_travel <= TapTolerance && sender is GraphicsView view)
        {
            var chart = DrawableFor(view);

            if (chart is not null && chart.SelectedIndex >= 0)
            {
                var hit = chart.BubbleHit;

                var inside = hit.Width > 0
                    && _tapX >= hit.X && _tapX <= hit.X + hit.Width
                    && _tapY >= hit.Y && _tapY <= hit.Y + hit.Height;

                if (inside)
                {
                    await OpenSelectedDayAsync();
                    return;
                }
            }

            SelectBarAt(view, _tapX);
        }
    }

    private async Task SnapAsync(double from)
    {
        if (Math.Abs(from) < 0.001)
        {
            _dragDistance = 0;
            SetOffset(0);
            return;
        }

        _snapping = true;

        try
        {
            for (var i = 1; i <= SnapSteps; i++)
            {
                var t = i / (double)SnapSteps;
                var eased = 1 - (1 - t) * (1 - t);

                SetOffset(from * (1 - eased));
                await Task.Delay(16);
            }
        }
        finally
        {
            _dragDistance = 0;
            _snapping = false;
            SetOffset(0);
        }
    }

    private void SelectBarAt(GraphicsView view, float x)
    {
        if (DrawableFor(view) is null) return;

        var plotWidth = view.Width;
        if (plotWidth <= 0) return;

        var index = (int)(x / (plotWidth / 7));

        if (index < 0 || index > 6) index = -1;

        SetSelection(_selectedIndex == index ? -1 : index);
    }

    // ===================== Calendar =====================

    private async void OnOpenCalendar(object sender, TappedEventArgs e)
    {
        _calendarMonth = new DateTime(_rangeStart.Year, _rangeStart.Month, 1);

        _ = SheetOverlay.ShowAsync(CalendarOverlay, CalendarPanel, 40);

        if (_builtMonth == _calendarMonth && _builtVersion == DataStore.Version)
        {
            var cached = MonthDataOrEmpty(_calendarMonth);

            CalendarBuilder.Build(
                CalendarGrid,
                _calendarMonth,
                cached.T,
                cached.G,
                _settings.WeekStart,
                _rangeStart,
                DateTime.Today,
                OnCalendarDayPicked);

            _builtRange = _rangeStart.Date;

            return;
        }

        var data = await MonthDataAsync(_calendarMonth);
        BuildCalendar(_calendarMonth, data);
    }

    private (Dictionary<DateTime, NutritionTotals> T, Dictionary<DateTime, DailyTargets> G)
        MonthDataOrEmpty(DateTime monthStart)
    {
        if (_monthCache.TryGetValue(monthStart, out var cached)) return cached;

        return (new Dictionary<DateTime, NutritionTotals>(),
                new Dictionary<DateTime, DailyTargets>());
    }

    private async void OnPrevMonth(object sender, TappedEventArgs e)
    {
        _calendarMonth = _calendarMonth.AddMonths(-1);

        var data = await MonthDataAsync(_calendarMonth);
        BuildCalendar(_calendarMonth, data);
    }

    private async void OnNextMonth(object sender, TappedEventArgs e)
    {
        _calendarMonth = _calendarMonth.AddMonths(1);

        var data = await MonthDataAsync(_calendarMonth);
        BuildCalendar(_calendarMonth, data);
    }

    private void OnCalendarCloseClicked(object sender, EventArgs e)
    {
        _ = SheetOverlay.HideAsync(CalendarOverlay, CalendarPanel, 40);
    }

    private async void OnCalendarTodayClicked(object sender, EventArgs e)
    {
        SheetOverlay.HideNow(CalendarOverlay);

        ClearSelection();
        _rangeStart = DateTime.Today.AddDays(-6);

        SetOffset(0);
        ApplyWindow();

        await PreloadCalendarAsync();
    }

    private void OnCalendarDayPicked(DateTime date)
    {
        SheetOverlay.HideNow(CalendarOverlay);

        ClearSelection();

        _rangeStart = date.AddDays(6) > DateTime.Today
            ? DateTime.Today.AddDays(-6)
            : date.Date;

        SetOffset(0);
        ApplyWindow();
    }
}