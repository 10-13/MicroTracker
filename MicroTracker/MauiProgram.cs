using CommunityToolkit.Maui;
using MicroTracker.Services;
using MicroTracker.ViewModels;
using MicroTracker.Views;
namespace MicroTracker;
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit() // Обязательно
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });
        // Services
        builder.Services.AddSingleton<DatabaseService>();
        builder.Services.AddSingleton<App>();
        builder.Services.AddSingleton<INotificationManager, Platforms.Android.NotificationManagerImplementation>();
        // ViewModels & Pages
        builder.Services.AddTransient<MainViewModel>();
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<StatsViewModel>();
        builder.Services.AddTransient<StatsPage>();
        builder.Services.AddTransient<TasksViewModel>();
        builder.Services.AddTransient<TasksPage>();
        builder.Services.AddTransient<SettingsViewModel>();
        builder.Services.AddTransient<SettingsPage>();
        return builder.Build();
    }
}
