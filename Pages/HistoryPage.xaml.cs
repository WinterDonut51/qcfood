using QCFood.Charts;
using QCFood.Controls;
using QCFood.Models;
using QCFood.Services;

namespace QCFood.Pages;

public partial class HistoryPage : ContentPage
{
    private const int CacheDays = 60;
    private const double TapTolerance = 12;
    private const int SnapSteps = 7;

    private readonly LogService _log = new();
    private readonly TargetService _targets = new();
    private readonly AppSettings _settings = AppSettings.Instance;

    private readonly WeekBarChartDrawable _energy =
        new() { BarColor = Color.FromArgb("#0072CE"), Unit = "kJ" };

    private readonly WeekBarChartDrawable _protein =
        new() { BarColor = Color.FromArgb("#12B76A"), Unit = "g" };

    private readonly WeekBarChartDrawable _fat =
        new() { BarColor = Color.FromArgb("#C77700"), Unit = "g" };

    private readonly WeekBarChartDrawable _carbs =
        new() { BarColor = Color.FromArgb("#7B61D3"), Unit = "g" };

    private WeekBarChartDrawable[] Charts => new[] { _energy, _protein, _fat, _carbs };

    private DateTime _rangeStart = DateTime.Today.AddDays(-6);
    private DateTime _calendarMonth = DateTime.Today;

    private Dictionary<DateTime, NutritionTotals> _totals = new();
    private Dictionary<DateTime, DailyTargets> _goals = new();
    private readonly Dictionary<DateTime, (Dictionary<DateTime, NutritionTotals> T, Dictionary<DateTime, DailyTargets> G)> _monthCache = new();

    private bool _dragging;
    private bool _snapping;
    private double _lastX;
    private double _dragDistance;
    private double _travel;
    private float _tapX;

    public string RangeLine { get; private set; } = string.Empty;
    public string RelativeLine { get; private set; } = string.Empty;

    public HistoryPage()
    {
        InitializeComponent();
        BindingContext = this;

        EnergyChart.Drawable = _energy;
        ProteinChart.Drawable = _protein;
        FatChart.Drawable = _fat;
        CarbsChart.Drawable = _carbs;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        _rangeStart = DateTime.Today.AddDays(-6);
        _monthCache.Clear();

        await LoadAsync();
    }

    protected override bool OnBackButtonPressed()
    {
        if (CalendarOverlay.IsVisible)
        {
            CalendarOverlay.IsVisible = false;
            Unblur();
            return true;
        }

        _ = Shell.Current.GoToAsync("//entry");
        return true;
    }

    private void Blur() => BlurBackdrop.Set(PageContent, true);

    private void Unblur() => BlurBackdrop.Set(PageContent, false);

    // ===================== Data =====================

    private async Task LoadAsync()
    {
        var start = DateTime.Today.AddDays(-(CacheDays - 1));

        _totals = await _log.GetRangeTotalsAsync(start, CacheDays);
        _goals = await _targets.GetRangeAsync(start, CacheDays);

        ApplyWindow();
    }

    private NutritionTotals TotalsFor(DateTime day) =>
        _totals.TryGetValue(day.Date, out var t) ? t : NutritionTotals.Zero;

    private DailyTargets GoalsFor(DateTime day) =>
        _goals.TryGetValue(day.Date, out var g) ? g : DailyTargets.Empty;

    private void ApplyWindow()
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

            chart.SelectedIndex = -1;
        }

        Fill(_energy, t => t.Kj, g => g.EnergyKj);
        Fill(_protein, t => t.Protein, g => g.ProteinG);
        Fill(_fat, t => t.Fat, g => g.FatG);
        Fill(_carbs, t => t.Carbs, g => g.CarbsG);

        InvalidateAll();

        RangeLine = RangeText(_rangeStart);
        RelativeLine = RelativeText(_rangeStart);

        OnPropertyChanged(nameof(RangeLine));
        OnPropertyChanged(nameof(RelativeLine));
    }

    private static string RangeText(DateTime start)
    {
        var end = start.AddDays(6);

        return start.Month == end.Month
            ? $"{start:ddd d} – {end:ddd d MMM}"
            : $"{start:ddd d MMM} – {end:ddd d MMM}";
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

    private void SetOffset(double offset, bool showLabel)
    {
        foreach (var chart in Charts)
        {
            chart.Offset = offset;
            chart.ShowGoalLabel = showLabel;
        }

        InvalidateAll();
    }

    /// <summary>The drawable now spans the full card width, so a slot is simply width / 7.</summary>
    private double SlotWidth()
    {
        var width = EnergyChart.Width;

        if (width <= 40) width = Width - 52;

        return width > 0 ? width / 7.0 : 45;
    }

    private bool CanShift(int days) =>
        _rangeStart.AddDays(days).AddDays(6).Date <= DateTime.Today;

    private void Shift(int days)
    {
        if (!CanShift(days)) return;

        _rangeStart = _rangeStart.AddDays(days);
        ApplyWindow();
    }

    private void OnPreviousDay(object sender, TappedEventArgs e)
    {
        if (_snapping) return;

        SetOffset(0, true);
        Shift(-1);
    }

    private void OnNextDay(object sender, TappedEventArgs e)
    {
        if (_snapping) return;

        SetOffset(0, true);
        Shift(1);
    }

    // ===================== Chart touch =====================

    private void OnChartStart(object sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0 || _snapping) return;

        _dragging = true;
        _lastX = e.Touches[0].X;
        _tapX = e.Touches[0].X;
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

        if (_dragDistance >= slot) { if (!CanShift(-1)) _dragDistance = slot * 0.999; else { Shift(-1); _dragDistance -= slot; } }

        if (_dragDistance <= -slot) { if (!CanShift(1)) _dragDistance = -slot * 0.999; else { Shift(1); _dragDistance += slot; } }

        SetOffset(Math.Clamp(_dragDistance / slot, -1, 1), showLabel: false);
    }

    /// <summary>
    /// On release the remainder is animated to zero, so the chart always settles exactly
    /// on a day. Past half a slot the window commits; under half it springs back.
    /// </summary>
    private async void OnChartEnd(object sender, TouchEventArgs e)
    {
        if (!_dragging) return;

        _dragging = false;

        var slot = SlotWidth();
        var travelled = Math.Clamp(_dragDistance / slot, -1, 1);

        if (slot > 0)
        {
            if (_dragDistance >= slot / 2 && CanShift(-1))
            {
                Shift(-1);
                _dragDistance -= slot;
            }
            else if (_dragDistance <= -slot / 2 && CanShift(1))
            {
                Shift(1);
                _dragDistance += slot;
            }
        }

        var leftover = slot > 0 ? Math.Clamp(_dragDistance / slot, -1, 1) : 0;

        await SnapAsync(leftover);

        if (_travel <= TapTolerance && sender is GraphicsView view)
            SelectBarAt(view, _tapX);
    }

    private async Task SnapAsync(double from)
    {
        if (Math.Abs(from) < 0.001)
        {
            _dragDistance = 0;
            SetOffset(0, showLabel: true);
            return;
        }

        _snapping = true;

        try
        {
            for (var i = 1; i <= SnapSteps; i++)
            {
                var t = i / (double)SnapSteps;
                var eased = 1 - (1 - t) * (1 - t);

                SetOffset(from * (1 - eased), showLabel: false);
                await Task.Delay(16);
            }
        }
        finally
        {
            _dragDistance = 0;
            _snapping = false;
            SetOffset(0, showLabel: true);
        }
    }

    private void SelectBarAt(GraphicsView view, float x)
    {
        WeekBarChartDrawable? chart = view == EnergyChart ? _energy
            : view == ProteinChart ? _protein
            : view == FatChart ? _fat
            : view == CarbsChart ? _carbs
            : null;

        if (chart is null) return;

        var plotWidth = view.Width;

        if (plotWidth <= 0) return;

        var index = (int)(x / (plotWidth / 7));
        if (index < 0 || index > 6) index = -1;

        chart.SelectedIndex = chart.SelectedIndex == index ? -1 : index;
        view.Invalidate();
    }

    // ===================== Calendar =====================

    private async void OnOpenCalendar(object sender, TappedEventArgs e)
    {
        _calendarMonth = new DateTime(_rangeStart.Year, _rangeStart.Month, 1);

        CalendarOverlay.IsVisible = true;
        Blur();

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
        CalendarOverlay.IsVisible = false;
        Unblur();
    }

    private void OnCalendarTodayClicked(object sender, EventArgs e)
    {
        CalendarOverlay.IsVisible = false;
        Unblur();

        _rangeStart = DateTime.Today.AddDays(-6);

        SetOffset(0, true);
        ApplyWindow();
    }

    private async Task RenderCalendarAsync()
    {
        var monthStart = new DateTime(_calendarMonth.Year, _calendarMonth.Month, 1);

        CalendarMonthLabel.Text = monthStart.ToString("MMMM yyyy");

        if (!_monthCache.TryGetValue(monthStart, out var data))
        {
            var dayCount = DateTime.DaysInMonth(monthStart.Year, monthStart.Month);

            var totals = await _log.GetRangeTotalsAsync(monthStart, dayCount);
            var goals = await _targets.GetRangeAsync(monthStart, dayCount);

            data = (totals, goals);
            _monthCache[monthStart] = data;
        }

        CalendarBuilder.Build(
            CalendarGrid,
            monthStart,
            data.T,
            data.G,
            _settings.WeekStart,
            _rangeStart,
            DateTime.Today,
            OnCalendarDayPicked);
    }

    private void OnCalendarDayPicked(DateTime date)
    {
        CalendarOverlay.IsVisible = false;
        Unblur();

        _rangeStart = date.AddDays(6) > DateTime.Today
            ? DateTime.Today.AddDays(-6)
            : date.Date;

        SetOffset(0, true);
        ApplyWindow();
    }
}