using SQLite;
namespace MicroTracker.Models;
public class TaskItem
{
    [PrimaryKey]
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; }
    public int DailyTarget { get; set; }
    public string ImagePath { get; set; }
    public bool IsActive { get; set; } = true;
}
