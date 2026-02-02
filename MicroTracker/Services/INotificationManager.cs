namespace MicroTracker.Services;
public interface INotificationManager
{
    void StartOrUpdateService(int current, int total);
    void StopService();
}
