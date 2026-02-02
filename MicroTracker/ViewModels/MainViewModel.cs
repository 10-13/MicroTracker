using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MicroTracker.Models;
using MicroTracker.Services;
namespace MicroTracker.ViewModels;
public partial class MainViewModel : ObservableObject
{
    private readonly DatabaseService _db;
    private readonly INotificationManager _notify;
    private Guid? future = null;

    [ObservableProperty]
    private string taskTitle = "Загрузка...";

    [ObservableProperty]
    private string progressText;

    [ObservableProperty]
    private string imagePath;

    [ObservableProperty]
    private bool hasActiveTask;

    private DailyProgress _currentProgress;

    public MainViewModel(DatabaseService db, INotificationManager notify)
    {
        _db = db;
        _notify = notify;

        WeakReferenceMessenger.Default.Register<string, string>(
            this, "Refresh", async (r, m) => await LoadRandomTask());

        WeakReferenceMessenger.Default.Register<string, string>(
            this, "SelectTask", async (r, id) => await LoadSpecificTask(id));
    }

    [RelayCommand]
    public async Task LoadSpecificTask(string taskId)
    {
        if (Guid.TryParse(taskId, out var taskGuid))
        {
            future = taskGuid;
        }
    }

    private async Task LoadTask()
    {
        if (_currentProgress != null)
        {
            var info = await _db.GetTaskInfoAsync(_currentProgress.TaskId);
            TaskTitle = info.Title;
            ImagePath = info.ImagePath;
            ProgressText = $"{_currentProgress.CurrentCount} / {_currentProgress.TargetForToday}";
            HasActiveTask = true;
        }
        else
        {
            TaskTitle = "Нет задач";
            ProgressText = "Добавьте задачи в меню";
            ImagePath = null;
            HasActiveTask = false;
        }
    }

    [RelayCommand]
    public async Task LoadRandomTask()
    {
        await _db.InitAsync();

        if (future != null)
        {
            _currentProgress = await _db.GetTaskProgress(future.Value);
            future = null;
        }
        else
        {
            _currentProgress = await _db.GetRandomTaskAsync();
        }

        await LoadTask();
        await UpdateService();
    }

    [RelayCommand]
    public async Task PerformTask()
    {
        if (_currentProgress == null) return;

        await _db.IncrementProgressAsync(_currentProgress);

        // Вибрация для тактильного отклика
        try { HapticFeedback.Perform(HapticFeedbackType.Click); } catch { }

        // Обновляем UI
        ProgressText = $"{_currentProgress.CurrentCount} / {_currentProgress.TargetForToday}";

        // Обновляем сервис
        await UpdateService();

        // Если выполнено, меняем задачу
        if (_currentProgress.CurrentCount % _currentProgress.TargetForToday == 0)
        {
            await LoadRandomTask();
        }
    }

    private async Task UpdateService()
    {
        Static.ExceptionHandling.RunWrapped(async () =>
        {
            var stats = await _db.GetTotalStatsAsync();
            _notify.StartOrUpdateService(stats.current, stats.total);
        });
    }
}
