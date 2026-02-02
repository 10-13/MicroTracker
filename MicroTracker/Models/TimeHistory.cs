using SQLite;
namespace MicroTracker.Models;
public class TimeHistory
{
    [PrimaryKey]
    public string DateKey { get; set; } // yyyy-MM-dd
    public string HourlyDataJson { get; set; } // JSON int[24]
}
