using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TimeMirror.Core.Enums;

namespace TimeMirror.Core.Models
{

    public class TaskItem
    {
        public int TaskID { get; set; }
        public int AgendaID { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public DateTime DueDate { get; set; }

        // Issue #17 - Vincent: true once the user marks the task as done.
        public bool IsCompleted { get; set; }

        // US #119 - Planned vs Actual Time
        public int? PlannedMinutes { get; set; }
        public int? ActualMinutes { get; set; }
        public string? CompletionNotes { get; set; }

        public List<TaskSession> Sessions { get; set; } = new();

        public TaskPriority Priority { get; set; } = TaskPriority.Low;
    }
}
