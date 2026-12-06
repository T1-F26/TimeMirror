using TimeMirror.App.Services;
using TimeMirror.Core.Interfaces.Repositories;
using TimeMirror.Core.Models;

var start = new DateTime(2026, 12, 5);
var end = start.AddDays(1);
var repo = new FakeRepository();
var service = new AnalyticsService(repo);

ActivityRecord Record(string name, int offset, int? seconds, int? taskId = null, int user = 1)
{
    var record = new ActivityRecord
    {
        UserID = user, ApplicationName = name, StartTime = start.AddSeconds(offset),
        EndTime = seconds.HasValue ? start.AddSeconds(offset + seconds.Value) : null
    };
    if (taskId.HasValue)
    {
        record.SessionID = taskId;
        record.Session = new TaskSession { SessionID = taskId.Value, TaskID = taskId.Value,
            Task = new TaskItem { TaskID = taskId.Value, Title = "Same title", IsCompleted = false } };
    }
    return record;
}

void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
    Console.WriteLine("PASS: " + message);
}

repo.Records = new() { Record("Chrome", 0, 60, 1), Record("chrome - Tab", 60, 90, 1),
    Record("Editor", 150, 30), Record("Ignored", 180, null), Record("Invalid", 190, -1),
    Record("Other user", 0, 500, user: 2) };
var summary = await service.GetAnalyticsAsync(1, start, end);
Check(summary.TotalSeconds == 180, "Total and invalid/unfinished/other user exclusion");
Check(summary.TaskRelatedSeconds == 150 && summary.GeneralActivitySeconds == 30, "Task and general totals");
Check(summary.ApplicationBreakdown.Count == 2 && summary.ApplicationBreakdown[0].DurationSeconds == 150, "Normalized application grouping");
Check(Math.Abs(summary.TaskBreakdown[0].Percentage - 83.3333333333333) < 0.00001, "Percentage of total");
Check(summary.TaskBreakdown.Sum(t => t.DurationSeconds) == summary.TotalSeconds, "Task breakdown reconciles");
Check(summary.ApplicationBreakdown.Sum(a => a.DurationSeconds) == summary.TotalSeconds, "Application breakdown reconciles");
repo.Records = new() { Record("Chrome", -60, 120, 1), Record("Chrome", 86370, 60, 2) };
summary = await service.GetAnalyticsAsync(1, start, end);
Check(summary.TotalSeconds == 90, "Both date boundaries clipped");
Check(summary.TaskBreakdown.Count == 2, "Identical task titles remain separate");
summary = await service.GetAnalyticsAsync(1, end.AddDays(1), end.AddDays(2));
Check(summary.TotalSeconds == 0 && summary.TaskBreakdown.Count == 0 && summary.ApplicationBreakdown.Count == 0, "Empty range");
var calls = repo.Calls;
try { await service.GetAnalyticsAsync(1, end, start); throw new Exception("Expected invalid range error"); }
catch (ArgumentException) { Check(repo.Calls == calls, "Invalid range rejected before retrieval"); }
try { await service.GetAnalyticsAsync(0, start, end); throw new Exception("Expected invalid user error"); }
catch (ArgumentOutOfRangeException) { Check(repo.Calls == calls, "Invalid user rejected before retrieval"); }
var broken = Record("Chrome", 0, 60); broken.SessionID = 42; repo.Records = new() { broken };
try { await service.GetAnalyticsAsync(1, start, end); throw new Exception("Expected missing navigation error"); }
catch (InvalidOperationException) { Console.WriteLine("PASS: Missing navigation rejected"); }

class FakeRepository : IActivityTrackingRepository
{
    public List<ActivityRecord> Records { get; set; } = new();
    public int Calls { get; private set; }
    public Task<List<ActivityRecord>> GetByDateRangeAsync(int userId, DateTime startDate, DateTime endDate)
    {
        Calls++;
        return Task.FromResult(Records);
    }
    public Task<ActivityRecord?> GetByIdAsync(int activityId) => throw new NotSupportedException();
    public Task<List<ActivityRecord>> GetByUserIdAsync(int userId) => throw new NotSupportedException();
    public Task<List<ActivityRecord>> GetBySessionIdAsync(int sessionId) => throw new NotSupportedException();
    public Task AddAsync(ActivityRecord activity) => throw new NotSupportedException();
    public Task UpdateAsync(ActivityRecord activity) => throw new NotSupportedException();
}
