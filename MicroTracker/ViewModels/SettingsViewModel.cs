using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MicroTracker.Services;
namespace MicroTracker.ViewModels;
public partial class SettingsViewModel : ObservableObject
{
    private readonly INotificationManager _notify;
    private readonly DatabaseService _db;
    public SettingsViewModel(DatabaseService db, INotificationManager notify)
    {
        _db = db;
        _notify = notify;
    }
    [RelayCommand]
    public async Task ImportFromFile()
    {
        await _db.ImportDatabaseFromFileAsync();
    }
    [RelayCommand]
    public async Task ExportToDownloads()
    {
        await _db.ExportDatabaseToDownloadsAsync();
    }
    [RelayCommand]
    public async Task LoadFromBuffer()
    {
        await _db.LoadTasksFromBuffer();
    }
    [RelayCommand]
    public async Task StoreToBuffer()
    {
        await _db.StoreTasksToBuffer();
    }

    [RelayCommand]
    public async Task UpdateTargets()
    {
        await _db.UpdateAllTargetsFromTasksAsync();
    }
    [RelayCommand]
    public void StopService()
    {
        _notify?.StopService();
        Application.Current.Quit();
    }
    [RelayCommand]
    public async Task CleanData()
    {
        await _db.CleanUpAsync();
        await Application.Current.MainPage.DisplayAlert("Готово", "Мусор удален", "OK");
    }
}
