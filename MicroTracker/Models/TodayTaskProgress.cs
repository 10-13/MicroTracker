namespace MicroTracker.Models;
public class TodayTaskProgress
{
    public Guid TaskId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Current { get; set; }
    public int Target { get; set; }
}