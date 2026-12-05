using System;
using System.Linq;
using System.Threading.Tasks;
using TimeMirror.Core.Interfaces.Repositories;
using TimeMirror.Core.Interfaces.Services;
using TimeMirror.Core.Models;

namespace TimeMirror.App.Services
{
    public class ComparisonService : IComparisonService
    {
        private readonly ITaskRepository _taskRepository;

        public ComparisonService(ITaskRepository taskRepository)
        {
            _taskRepository = taskRepository;
        }

        public async Task<ComparisonSummary> GetComparisonAsync(int userId)
        {
            if (userId <= 0)
                throw new ArgumentOutOfRangeException(nameof(userId));

            var tasks = await _taskRepository
                .GetCompletedTasksAsync(userId);

            var summary = new ComparisonSummary();

            // Only include tasks with valid planned and actual durations.
            foreach (var task in tasks)
            {
                if (!task.PlannedMinutes.HasValue ||
                    !task.ActualMinutes.HasValue)
                {
                    continue;
                }

                if (task.PlannedMinutes.Value <= 0 ||
                    task.ActualMinutes.Value < 0)
                {
                    continue;
                }

                summary.Tasks.Add(new TaskComparison
                {
                    TaskID = task.TaskID,
                    Title = task.Title,
                    DueDate = task.DueDate,
                    PlannedMinutes = task.PlannedMinutes.Value,
                    ActualMinutes = task.ActualMinutes.Value
                });
            }

            // Calculate averages if comparison data exists.
            if (summary.Tasks.Count > 0)
            {
                summary.AveragePlannedMinutes =
                    summary.Tasks.Average(t => t.PlannedMinutes);

                summary.AverageActualMinutes =
                    summary.Tasks.Average(t => t.ActualMinutes);

                summary.AverageDifferenceMinutes =
                    summary.Tasks.Average(t => t.DifferenceMinutes);
                summary.MeanAbsoluteErrorMinutes = summary.Tasks.Average(t => Math.Abs((double)t.DifferenceMinutes));
            }

            return summary;
        }
    }
}
