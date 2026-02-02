using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;
using Android.Content.PM;
namespace MicroTracker.Platforms.Android;
[Service(ForegroundServiceType = global::Android.Content.PM.ForegroundService.TypeDataSync)]
public class TrackerService : Service
{
    public const string CHANNEL_ID = "MicroTrackerChannel";
    public const int NOTIFICATION_ID = 101;
    public override IBinder OnBind(Intent intent) => null;
    public override StartCommandResult OnStartCommand(Intent intent, StartCommandFlags flags, int startId)
    {
        CreateNotificationChannel();
        int current = intent.GetIntExtra("current", 0);
        int total = intent.GetIntExtra("total", 1);
        if (total == 0) total = 1;
        var notification = BuildNotification(current, total);
        StartForeground(NOTIFICATION_ID, notification);
        return StartCommandResult.Sticky;
    }
    private Notification BuildNotification(int current, int total)
    {
        // Интент открывает приложение
        var launchIntent = PackageManager.GetLaunchIntentForPackage(PackageName);
        var pendingIntent = PendingIntent.GetActivity(this, 0, launchIntent, PendingIntentFlags.Immutable);
        int progressPercent = (int)((double)current / total * 100);
       
        // Меняем текст при перевыполнении
        string contentText = $"Выполнено: {current} из {total}";
        if (current > total) contentText += " (Перевыполнение!)";
        var builder = new NotificationCompat.Builder(this, CHANNEL_ID)
            .SetContentTitle("MicroTracker")
            .SetContentText(contentText)
            // Вставь сюда свой ресурс иконки, например Resource.Drawable.abc_ic_star_black_16dp
            // Если нет, используй системную:
            .SetSmallIcon(global::Android.Resource.Drawable.IcMenuMyCalendar)
            .SetContentIntent(pendingIntent)
            .SetOngoing(true)
            .SetOnlyAlertOnce(true) // Чтобы не пиликало каждый раз
            .SetPriority(NotificationCompat.PriorityLow)
            .SetProgress(total, current, false);
        return builder.Build();
    }
    private void CreateNotificationChannel()
    {
        if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
        {
            var channel = new NotificationChannel(CHANNEL_ID, "Daily Tracker", NotificationImportance.Low);
            var manager = GetSystemService(NotificationService) as NotificationManager;
            manager.CreateNotificationChannel(channel);
        }
    }
}
