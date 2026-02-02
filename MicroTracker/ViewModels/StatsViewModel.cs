// FILE: ViewModels/StatsViewModel.cs
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MicroTracker.Models;
using MicroTracker.Services;

namespace MicroTracker.ViewModels;

public partial class StatsViewModel : ObservableObject
{
    private readonly DatabaseService _db;
    private bool _isInitialized = false; // Флаг кеширования

    // --- Состояние вкладок ---
    [ObservableProperty] private bool isProgressVisible;
    [ObservableProperty] private bool isHistoryVisible;
    [ObservableProperty] private bool isTimeVisible;

    [ObservableProperty] private Color progressTabColor;
    [ObservableProperty] private Color historyTabColor;
    [ObservableProperty] private Color timeTabColor;

    // --- Раздел 1: Прогресс (Обновляется всегда) ---
    [ObservableProperty] private string efficiencyText;
    [ObservableProperty] private string efficiencyDescription;
    [ObservableProperty] private ObservableCollection<TodayTaskProgress> todayTasks;

    // --- Раздел 2: История (Кешируется) ---
    [ObservableProperty] private ObservableCollection<ChartBar> last7DaysChart;
    [ObservableProperty] private ObservableCollection<ChartBar> last4WeeksChart;

    // --- Раздел 3: Время ---
    [ObservableProperty] private ObservableCollection<ChartBar> hoursToday; // Обновляется всегда
    [ObservableProperty] private ObservableCollection<ChartBar> hoursWeek;  // Кешируется
    [ObservableProperty] private ObservableCollection<ChartBar> hoursMonth; // Кешируется

    public StatsViewModel(DatabaseService db)
    {
        _db = db;
        TodayTasks = new();
        Last7DaysChart = new();
        Last4WeeksChart = new();
        HoursToday = new();
        HoursWeek = new();
        HoursMonth = new();

        SwitchTab("Progress");
    }

    [RelayCommand]
    public void SwitchTab(string tabName)
    {
        IsProgressVisible = tabName == "Progress";
        IsHistoryVisible = tabName == "History";
        IsTimeVisible = tabName == "Time";

        var activeColor = Color.FromArgb("#004d00");
        var inactiveColor = Colors.Gray;

        ProgressTabColor = IsProgressVisible ? activeColor : inactiveColor;
        HistoryTabColor = IsHistoryVisible ? activeColor : inactiveColor;
        TimeTabColor = IsTimeVisible ? activeColor : inactiveColor;
    }

    [RelayCommand]
    public async Task LoadStats()
    {
        // 1. Всегда обновляем "Сегодняшние" данные (Прогресс и Часы сегодня)
        await LoadLiveSection();

        // 2. Если запускаем первый раз - грузим историю и тяжелые графики
        if (!_isInitialized)
        {
            await LoadCachedSections();
            _isInitialized = true;
        }
    }

    // Загрузка данных, которые меняются в реальном времени
    private async Task LoadLiveSection()
    {
        // --- А. Прогресс и эффективность ---
        var todayStr = DateTime.Today.ToString("yyyy-MM-dd");
        List<Models.DailyProgress> todayData = (await _db.GetDailyProgressAsync()).Where(a => a.DateStr == todayStr).ToList();

        var tasks = await _db.GetActiveTasksAsync();
        var taskDict = tasks.ToDictionary(t => t.Id, t => t.Title ?? "Без названия");

        var list = todayData.Select(p => new TodayTaskProgress
        {
            Title = taskDict.GetValueOrDefault(p.TaskId, "Неизвестно"),
            Current = p.CurrentCount,
            Target = p.TargetForToday,
            TaskId = p.TaskId
        }).ToList();

        TodayTasks = new ObservableCollection<TodayTaskProgress>(list);

        double eff = CalculateDailyEfficiency(todayData);
        EfficiencyText = $"{eff:F0}%";

        if (!todayData.Any()) EfficiencyDescription = "Нет задач на сегодня";
        else if (eff >= 100) EfficiencyDescription = "Отличная работа!";
        else EfficiencyDescription = "Нужно поднажать";

        int[] todayHours = await _db.GetHourlyStatsForRangeAsync(0);
        HoursToday = new ObservableCollection<ChartBar>(CreateHeatmap(todayHours));
    }

    // Загрузка исторических данных (тяжелая операция)
    private async Task LoadCachedSections()
    {
        var historyData = await _db.GetHistoryAsync(35);

        // --- История: 7 дней ---
        var last7 = new List<ChartBar>();
        for (int i = 6; i >= 0; i--)
        {
            var date = DateTime.Today.AddDays(-i);
            var dateStr = date.ToString("yyyy-MM-dd");
            var dayItems = historyData.Where(x => x.DateStr == dateStr).ToList();
            double eff = CalculateDailyEfficiency(dayItems);

            last7.Add(new ChartBar
            {
                Label = date.ToString("ddd"),
                Value = eff,
                HeightRequest = (eff / 100.0) * 150,
                ValueLabel = $"{eff:F0}",
                Color = eff >= 100 ? Color.FromArgb("#008000") : Color.FromArgb("#909090")
            });
        }
        Last7DaysChart = new ObservableCollection<ChartBar>(last7);

        // --- История: 4 недели ---
        var last4Weeks = new List<ChartBar>();
        for (int i = 3; i >= 0; i--)
        {
            var endDay = DateTime.Today.AddDays(-i * 7);
            var startDay = endDay.AddDays(-6);
            var weekEfficiencies = new List<double>();
            for (var d = startDay; d <= endDay; d = d.AddDays(1))
            {
                var dStr = d.ToString("yyyy-MM-dd");
                var dItems = historyData.Where(x => x.DateStr == dStr).ToList();
                if (dItems.Any()) weekEfficiencies.Add(CalculateDailyEfficiency(dItems));
            }
            double avgEff = weekEfficiencies.Any() ? weekEfficiencies.Average() : 0;

            last4Weeks.Add(new ChartBar
            {
                Label = $"{startDay:dd.MM}",
                Value = avgEff,
                HeightRequest = (avgEff / 100.0) * 150,
                ValueLabel = $"{avgEff:F0}",
                Color = avgEff >= 80 ? Color.FromArgb("#004d00") : Color.FromArgb("#505050")
            });
        }
        Last4WeeksChart = new ObservableCollection<ChartBar>(last4Weeks);

        // --- Время: Неделя и Месяц ---
        // Эти данные меняются незначительно в течение дня, грузим 1 раз за сессию
        HoursWeek = new ObservableCollection<ChartBar>(CreateHeatmap(await _db.GetHourlyStatsForRangeAsync(7)));
        HoursMonth = new ObservableCollection<ChartBar>(CreateHeatmap(await _db.GetHourlyStatsForRangeAsync(30)));
    }

    private double CalculateDailyEfficiency(List<DailyProgress> items)
    {
        if (items == null || !items.Any()) return 0;
        double sumCurrent = items.Sum(x => x.CurrentCount);
        double sumTarget = items.Sum(x => x.TargetForToday);
        if (sumTarget == 0) return 0;

        bool allCompleted = items.All(x => x.CurrentCount >= x.TargetForToday);
        if (allCompleted)
        {
            return (sumCurrent / sumTarget) * 100.0;
        }
        else
        {
            double sumUnder = 0;
            double sumOver = 0;
            foreach (var item in items)
            {
                if (item.CurrentCount < item.TargetForToday)
                    sumUnder += (item.TargetForToday - item.CurrentCount);
                if (item.CurrentCount > item.TargetForToday)
                    sumOver += (item.CurrentCount - item.TargetForToday);
            }
            double numerator = sumCurrent - sumOver;
            if (numerator < 0) numerator = 0;
            return (numerator / sumTarget) * 100.0;
        }
    }

    private List<ChartBar> CreateHeatmap(int[] hours)
    {
        var max = hours.Max();
        if (max == 0) max = 1;
        var list = new List<ChartBar>();
        for (int i = 0; i < 24; i++)
        {
            double intensity = (double)hours[i] / max;
            var color = Color.FromArgb("#008000").WithAlpha((float)(0.2 + (intensity * 0.8)));
            list.Add(new ChartBar
            {
                Label = i.ToString(),
                Value = hours[i],
                Color = hours[i] > 0 ? color : Color.FromArgb("#202020"),
                HeightRequest = 20 + (intensity * 30)
            });
        }
        return list;
    }

    [RelayCommand]
    public async Task SelectTask(TodayTaskProgress progress)
    {
        WeakReferenceMessenger.Default.Send<string, string>(progress.TaskId.ToString(), "SelectTask");

        await Shell.Current.GoToAsync("///MainPage");
    }
}