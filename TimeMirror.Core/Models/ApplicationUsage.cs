namespace TimeMirror.Core.Models;

public class ApplicationUsage
{
    public string ApplicationName { get; set; } = "";
    public double DurationSeconds { get; set; }
    public double Percentage { get; set; }
}
