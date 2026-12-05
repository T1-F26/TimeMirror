using System;
using System.Collections.Generic;

namespace TimeMirror.Core.Models
{
    public class ComparisonSummary
    {
        public List<TaskComparison> Tasks { get; set; } = new();

        public double AveragePlannedMinutes { get; set; }
        public double AverageActualMinutes { get; set; }
        public double AverageDifferenceMinutes { get; set; }
        public double MeanAbsoluteErrorMinutes { get; set; }
    }

    public class TaskComparison
    {
        public int TaskID { get; set; }
        public string Title { get; set; } = "";
        public DateTime DueDate { get; set; }

        public int PlannedMinutes { get; set; }
        public int ActualMinutes { get; set; }

        public int DifferenceMinutes => ActualMinutes - PlannedMinutes;
    }
}
