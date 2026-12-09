using Xunit;
using Moq;
using TimeMirror.Core.Enums;
using TimeMirror.Core.Models;
using TimeMirror.Core.Services;
using TimeMirror.Core.Interfaces.Repositories;

namespace TimeMirror.UnitTests;

public class TaskServiceTests
{
    private readonly Mock<ITaskRepository> _repo = new();

    private TaskService Service => new(_repo.Object);

    private static TaskItem ValidTask() => new()
    {
        TaskID = 1,
        AgendaID = 1,
        Title = "Study",
        Description = "Review course material",
        DueDate = new DateTime(2026, 12, 15),
        Priority = TaskPriority.High,
        PlannedMinutes = 60
    };

    [Fact]
    public void CreateTask_TrimsTitleAndSaves()
    {
        var task = ValidTask();
        task.Title = "  Study  ";

        _repo.Setup(r => r.AddTask(1, task, 1))
             .Returns(task);

        var result = Service.CreateTask(task, 1, 1);

        Assert.Equal("Study", result.Title);

        _repo.Verify(
            r => r.AddTask(1, task, 1),
            Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateTask_RejectsEmptyTitle(string title)
    {
        var task = ValidTask();
        task.Title = title;

        Assert.Throws<ArgumentException>(
            () => Service.CreateTask(task, 1, 1));

        _repo.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1441)]
    public void CreateTask_RejectsInvalidDuration(int minutes)
    {
        var task = ValidTask();
        task.PlannedMinutes = minutes;

        Assert.Throws<ArgumentException>(
            () => Service.CreateTask(task, 1, 1));

        _repo.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    [InlineData(1440)]
    public void CreateTask_AcceptsValidDuration(int? minutes)
    {
        var task = ValidTask();
        task.PlannedMinutes = minutes;

        _repo.Setup(r => r.AddTask(1, task, 1))
             .Returns(task);

        Assert.Same(task, Service.CreateTask(task, 1, 1));
    }

    [Theory]
    [InlineData(TaskPriority.High)]
    [InlineData(TaskPriority.Low)]
    public void CreateTask_AcceptsPriority(TaskPriority priority)
    {
        var task = ValidTask();
        task.Priority = priority;

        _repo.Setup(r => r.AddTask(1, task, 1))
             .Returns(task);

        Assert.Equal(
            priority,
            Service.CreateTask(task, 1, 1).Priority);
    }

    [Fact]
    public void CreateTask_RejectsUndefinedPriority()
    {
        var task = ValidTask();
        task.Priority = (TaskPriority)999;

        Assert.Throws<ArgumentException>(
            () => Service.CreateTask(task, 1, 1));

        _repo.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateTask_PreservesOriginalAgenda()
    {
        var task = ValidTask();
        task.AgendaID = 999;

        _repo.Setup(r => r.GetByIdAsync(1))
             .ReturnsAsync(new TaskItem { AgendaID = 1 });

        _repo.Setup(r => r.UpdateAsync(task))
             .Returns(Task.CompletedTask);

        await Service.UpdateTaskAsync(task);

        Assert.Equal(1, task.AgendaID);
        _repo.Verify(r => r.UpdateAsync(task), Times.Once);
    }

    [Fact]
    public async Task UpdateTask_RejectsMissingTask()
    {
        _repo.Setup(r => r.GetByIdAsync(1))
             .ReturnsAsync((TaskItem?)null);

        await Assert.ThrowsAsync<ArgumentException>(
            () => Service.UpdateTaskAsync(ValidTask()));

        _repo.Verify(
            r => r.UpdateAsync(It.IsAny<TaskItem>()),
            Times.Never);
    }

    [Theory]
    [InlineData(0, 1, 60)]
    [InlineData(1, 0, 60)]
    [InlineData(1, 1, -1)]
    public async Task ManualDuration_RejectsInvalidInput(
        int userId, int taskId, int minutes)
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => Service.SetManualDurationAsync(
                userId, taskId, minutes));

        _repo.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(45)]
    [InlineData(120)]
    public async Task ManualDuration_SavesValidInput(int minutes)
    {
        _repo.Setup(r => r.SetActualMinutesAsync(1, 1, minutes))
             .Returns(Task.CompletedTask);

        await Service.SetManualDurationAsync(1, 1, minutes);

        _repo.Verify(
            r => r.SetActualMinutesAsync(1, 1, minutes),
            Times.Once);
    }
}
