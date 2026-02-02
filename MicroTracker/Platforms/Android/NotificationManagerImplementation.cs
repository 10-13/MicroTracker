using Android.Content;
using MicroTracker.Services;
using Android.OS;
using Application = Android.App.Application;


namespace MicroTracker.Platforms.Android;
public class NotificationManagerImplementation : INotificationManager
{
    public void StartOrUpdateService(int current, int total)
    {
        var intent = new Intent(Application.Context, typeof(TrackerService));
        intent.PutExtra("current", current);
        intent.PutExtra("total", total);
        if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
            Application.Context.StartForegroundService(intent);
        else
            Application.Context.StartService(intent);
    }
    public void StopService()
    {
        var intent = new Intent(Application.Context, typeof(TrackerService));
        Application.Context.StopService(intent);
    }
}
