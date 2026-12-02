using System;
using System.Collections.Generic;

namespace TimeMirror.Core.Models
{
    public class TaskSession
    {
        public int SessionID { get; set; }
        public int TaskID { get; set; }

        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }

        public int? TotalMinutes { get; set; }

        // Navigation properties
        public TaskItem Task { get; set; } = null!;

        public List<ActivityRecord> Activities { get; set; } = new();
    }
}