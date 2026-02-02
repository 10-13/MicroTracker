using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.Maui.Core;  // Для Preferences, если нужно

namespace MicroTracker;
public partial class App : Application
{
    public App(MicroTracker.Services.DatabaseService db)  // Добавьте в DI в MauiProgram: builder.Services.AddSingleton<App>();
    {
        Static.ExceptionHandling.RunWrapped(InitializeComponent);
        MainPage = new AppShell();
        db.InitAsync();  // Инициализация БД при запуске
    }

    protected override void OnResume()
    {
        base.OnResume();
        WeakReferenceMessenger.Default.Send<string, string>("Refresh", "Refresh");
    }
}