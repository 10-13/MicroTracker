using SQLite;

namespace MicroTracker.Models;
public class DailyProgress
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public Guid TaskId { get; set; }
    public int CurrentCount { get; set; }
    public int TargetForToday { get; set; }
    public string DateStr { get; set; }  // 'yyyy-MM-dd'
}