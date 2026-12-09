using Xunit;
using Moq;
using TimeMirror.App.Services;
using TimeMirror.Core.Interfaces;
using TimeMirror.Core.Interfaces.Services;
using TimeMirror.Core.Models;

namespace TimeMirror.UnitTests;

public class DashboardServiceTests
{
    private readonly Mock<IAgendaService> _agenda = new();
    private readonly Mock<ITaskService> _tasks = new();
    private readonly Mock<IActivityTrackingService> _activity = new();

    private DashboardService Service => new(
        _agenda.Object, _tasks.Object, _activity.Object);

    [Fact]
    public async Task Dashboard_CountsAndFiltersTasks()
    {
        var today = DateTime.Today;

        _agenda.Setup(s => s.GetAgenda(1))
            .Returns(new Agenda { AgendaID = 1 });

        _tasks.Setup(s => s.GetTasksByAgendaIdAsync(1))
            .ReturnsAsync(new List<TaskItem>
            {
                new() { TaskID = 1, DueDate = today,
                        IsCompleted = true },
                new() { TaskID = 2, DueDate = today,
                        IsCompleted = false },
                new() { TaskID = 3, DueDate = today.AddDays(1),
                        IsCompleted = false },
                new() { TaskID = 4, DueDate = today.AddDays(1),
                        IsCompleted = true },
                new() { TaskID = 5, DueDate = today.AddDays(-1),
                        IsCompleted = false }
            });

        _activity.Setup(s => s.GetActivitiesAsync(1))
            .ReturnsAsync(new List<ActivityRecord>());

        var result = await Service.GetDashboardAsync(1);

        Assert.Equal(1, result.CompletedTaskCount);
        Assert.Equal(1, result.PendingTaskCount);
        Assert.Equal(3, result.UpcomingTasks.Count());
        Assert.DoesNotContain(result.UpcomingTasks,
            t => t.TaskID == 4 || t.TaskID == 5);
    }

    [Fact]
    public async Task Dashboard_HandlesMissingAgenda()
    {
        _agenda.Setup(s => s.GetAgenda(1))
            .Returns((Agenda?)null);

        _activity.Setup(s => s.GetActivitiesAsync(1))
            .ReturnsAsync(new List<ActivityRecord>());

        var result = await Service.GetDashboardAsync(1);

        Assert.Empty(result.UpcomingTasks);
        Assert.Equal(0, result.CompletedTaskCount);
        Assert.Equal(0, result.PendingTaskCount);
        Assert.Null(result.FrequentVisit);

        _tasks.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Dashboard_RejectsInvalidUser()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => Service.GetDashboardAsync(0));

        _agenda.VerifyNoOtherCalls();
        _tasks.VerifyNoOtherCalls();
        _activity.VerifyNoOtherCalls();
    }
}
