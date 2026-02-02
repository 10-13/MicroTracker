using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MicroTracker.Models;
using MicroTracker.Services;
using CommunityToolkit.Mvvm.Messaging;
namespace MicroTracker.ViewModels;
public partial class TasksViewModel : ObservableObject
{
    private readonly DatabaseService _db;
    [ObservableProperty] ObservableCollection<TaskItem> tasks;
   
    // Поля ввода
    [ObservableProperty] string newTitle;
    [ObservableProperty] string newTarget;
    [ObservableProperty] string newImagePath;
    [ObservableProperty] private Guid? editingTaskId;
    [ObservableProperty] private string addButtonText = "Добавить задачу";

    // В конструкторе
    public TasksViewModel(DatabaseService db)
    {
        _db = db;
        Tasks = new();
    }

    // В AddTask (теперь SaveTask)
    [RelayCommand]
    public async Task SaveTask()
    {
        if (string.IsNullOrWhiteSpace(NewTitle) || !int.TryParse(NewTarget, out int target))
            return;

        var task = EditingTaskId.HasValue
            ? await _db.GetTaskInfoAsync(EditingTaskId.Value)
            : new TaskItem();

        task.Title = NewTitle;
        task.DailyTarget = target;
        task.ImagePath = NewImagePath;

        await _db.SaveTaskAsync(task);

        NewTitle = string.Empty;
        NewTarget = string.Empty;
        NewImagePath = null;
        EditingTaskId = null;
        AddButtonText = "Добавить задачу";

        await LoadTasks();
        WeakReferenceMessenger.Default.Send("Refresh", "Refresh");
    }

    [RelayCommand]
    public async Task EditTask(TaskItem task)
    {
        NewTitle = task.Title;
        NewTarget = task.DailyTarget.ToString();
        NewImagePath = task.ImagePath;
        EditingTaskId = task.Id;
        AddButtonText = "Сохранить изменения";
    }
    [RelayCommand]
    public async Task LoadTasks()
    {
        var data = await _db.GetActiveTasksAsync();
        Tasks = new ObservableCollection<TaskItem>(data);
    }
    [RelayCommand]
    public async Task PickImage()
    {
        var result = await FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "Выберите картинку",
            FileTypes = FilePickerFileType.Images
        });
        if (result != null)
            NewImagePath = result.FullPath;
    }
    [RelayCommand]
    public async Task AddTask()
    {
        if (string.IsNullOrWhiteSpace(NewTitle) || !int.TryParse(NewTarget, out int target))
            return;
        var task = new TaskItem
        {
            Title = NewTitle,
            DailyTarget = target,
            ImagePath = NewImagePath
        };
        await _db.SaveTaskAsync(task);
       
        // Очистка
        NewTitle = string.Empty;
        NewTarget = string.Empty;
        NewImagePath = null;
        await LoadTasks();
        // Сигнал главной странице обновиться
        WeakReferenceMessenger.Default.Send("Refresh", "Refresh");
    }
    [RelayCommand]
    public async Task DeleteTask(TaskItem task)
    {
        await _db.SoftDeleteTaskAsync(task.Id);
        Tasks.Remove(task);
        WeakReferenceMessenger.Default.Send("Refresh", "Refresh");
    }
}
