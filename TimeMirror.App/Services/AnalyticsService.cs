using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TimeMirror.Core.Interfaces.Repositories;
using TimeMirror.Core.Interfaces.Services;
using TimeMirror.Core.Models;

namespace TimeMirror.App.Services;

public class AnalyticsService : IAnalyticsService
{
    private readonly IActivityTrackingRepository _repository;

    public AnalyticsService(IActivityTrackingRepository repository)
    {
        _repository = repository;
    }

    public async Task<AnalyticsSummary> GetAnalyticsAsync(
        int userId, DateTime start, DateTime endExclusive)
    {
        if (userId <= 0)
            throw new ArgumentOutOfRangeException(nameof(userId));

        if (endExclusive <= start)
            throw new ArgumentException("End must be after start.", nameof(endExclusive));

        var records = await _repository.GetByDateRangeAsync(userId, start, endExclusive);
        var activities = new List<(string Application, int? TaskID, string TaskTitle, double Seconds)>();

        foreach (var record in records)
        {
            // Only count finalized records belonging to this user.
            if (record.UserID != userId || record.EndTime is not DateTime end || end <= record.StartTime)
                continue;

            // Clip records that cross the selected date boundaries.
            var clippedStart = record.StartTime > start ? record.StartTime : start;
            var clippedEnd = end < endExclusive ? end : endExclusive;
            var seconds = (clippedEnd - clippedStart).TotalSeconds;
            if (seconds <= 0)
                continue;

            int? taskId = null;
            var taskTitle = "Unassigned activity";

            // A missing session or task is not the same as unassigned activity.
            if (record.SessionID.HasValue)
            {
                if (record.Session == null || record.Session.Task == null)
                    throw new InvalidOperationException($"Missing session or task for activity {record.ActivityID}.");

                taskId = record.Session.TaskID;
                taskTitle = record.Session.Task.Title;
            }

            activities.Add((NormalizeApplication(record.ApplicationName), taskId, taskTitle, seconds));
        }

        var total = activities.Sum(a => a.Seconds);
        if (total <= 0)
            return new AnalyticsSummary();

        var general = activities.Where(a => !a.TaskID.HasValue).Sum(a => a.Seconds);
        var taskRelated = activities.Where(a => a.TaskID.HasValue).Sum(a => a.Seconds);

        // Both breakdowns represent the same recorded time.
        var applications = activities
            .GroupBy(a => a.Application, StringComparer.OrdinalIgnoreCase)
            .Select(group => new ApplicationUsage
            {
                ApplicationName = group.Key,
                DurationSeconds = group.Sum(a => a.Seconds),
                Percentage = 100 * group.Sum(a => a.Seconds) / total
            })
            .OrderByDescending(a => a.DurationSeconds)
            .ThenBy(a => a.ApplicationName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var tasks = activities
            .GroupBy(a => a.TaskID)
            .Select(group => new TaskUsage
            {
                TaskID = group.Key,
                TaskTitle = group.First().TaskTitle,
                DurationSeconds = group.Sum(a => a.Seconds),
                Percentage = 100 * group.Sum(a => a.Seconds) / total
            })
            .OrderByDescending(t => t.DurationSeconds)
            .ThenBy(t => t.TaskID)
            .ToList();

        return new AnalyticsSummary
        {
            TotalSeconds = total,
            TaskRelatedSeconds = taskRelated,
            GeneralActivitySeconds = general,
            ApplicationBreakdown = applications,
            TaskBreakdown = tasks
        };
    }

    private static string NormalizeApplication(string name)
    {
        // The tracker stores either a process name or process - window title.
        var separator = name.IndexOf(" - ", StringComparison.Ordinal);
        return (separator >= 0 ? name[..separator] : name).Trim();
    }
}
