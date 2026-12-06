namespace TimeMirror.Core.Models;

public class TaskUsage
{
    public int? TaskID { get; set; }
    public string TaskTitle { get; set; } = "";
    public double DurationSeconds { get; set; }
    public double Percentage { get; set; }
}
