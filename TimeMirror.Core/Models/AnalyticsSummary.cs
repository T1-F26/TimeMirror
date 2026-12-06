using System;
using System.Collections.Generic;

namespace TimeMirror.Core.Models;

public class AnalyticsSummary
{
    public double TotalSeconds { get; set; }
    public double TaskRelatedSeconds { get; set; }
    public double GeneralActivitySeconds { get; set; }
    public IReadOnlyList<ApplicationUsage> ApplicationBreakdown { get; set; }
        = Array.Empty<ApplicationUsage>();
    public IReadOnlyList<TaskUsage> TaskBreakdown { get; set; }
        = Array.Empty<TaskUsage>();
}
