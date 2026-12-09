using Xunit;
using Moq;
using TimeMirror.App.Services;
using TimeMirror.Core.Models;
using TimeMirror.Core.Interfaces.Repositories;

namespace TimeMirror.UnitTests;

public class ComparisonServiceTests
{
    private readonly Mock<ITaskRepository> _repo = new();

    private ComparisonService Service => new(_repo.Object);

    private static TaskItem CreateTask(
        int id, int? planned, int? actual) => new()
    {
        TaskID = id,
        Title = $"Task {id}",
        IsCompleted = true,
        PlannedMinutes = planned,
        ActualMinutes = actual
    };

    [Fact]
    public async Task Comparison_CalculatesCorrectAverages()
    {
        _repo.Setup(r => r.GetCompletedTasksAsync(1))
            .ReturnsAsync(new List<TaskItem>
            {
                CreateTask(1, 90, 120),
                CreateTask(2, 60, 45),
                CreateTask(3, 60, 60)
            });

        var result = await Service.GetComparisonAsync(1);

        Assert.Equal(3, result.Tasks.Count);
        Assert.Equal(70d, result.AveragePlannedMinutes);
        Assert.Equal(75d, result.AverageActualMinutes);
        Assert.Equal(5d, result.AverageDifferenceMinutes);
        Assert.Equal(15d, result.MeanAbsoluteErrorMinutes);
    }

    [Fact]
    public async Task Comparison_ExcludesInvalidDurations()
    {
        _repo.Setup(r => r.GetCompletedTasksAsync(1))
            .ReturnsAsync(new List<TaskItem>
            {
                CreateTask(1, null, 60),
                CreateTask(2, 60, null),
                CreateTask(3, 0, 60),
                CreateTask(4, 60, -1),
                CreateTask(5, 60, 45)
            });

        var result = await Service.GetComparisonAsync(1);

        Assert.Single(result.Tasks);
        Assert.Equal(5, result.Tasks[0].TaskID);
    }

    [Fact]
    public async Task Comparison_AcceptsZeroActualMinutes()
    {
        _repo.Setup(r => r.GetCompletedTasksAsync(1))
            .ReturnsAsync(new List<TaskItem>
            {
                CreateTask(1, 60, 0)
            });

        var result = await Service.GetComparisonAsync(1);

        Assert.Single(result.Tasks);
        Assert.Equal(-60d, result.AverageDifferenceMinutes);
        Assert.Equal(60d, result.MeanAbsoluteErrorMinutes);
    }

    [Fact]
    public async Task Comparison_HandlesEmptyDataset()
    {
        _repo.Setup(r => r.GetCompletedTasksAsync(1))
            .ReturnsAsync(new List<TaskItem>());

        var result = await Service.GetComparisonAsync(1);

        Assert.Empty(result.Tasks);
    }

    [Fact]
    public async Task Comparison_RejectsInvalidUser()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => Service.GetComparisonAsync(0));

        _repo.VerifyNoOtherCalls();
    }
}
