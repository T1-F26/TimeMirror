using Xunit;
using Moq;
using TimeMirror.App.Services;
using TimeMirror.Core.Enums;
using TimeMirror.Core.Interfaces.Repositories;
using TimeMirror.Core.Interfaces.Services;
using TimeMirror.Core.Models;

namespace TimeMirror.UnitTests;

public class ActivityTrackingServiceTests
{
    private readonly Mock<IActivityTrackingRepository> _repo = new();
    private readonly Mock<IPermissionService> _permissions = new();
    private readonly Mock<ITaskRepository> _tasks = new();

    private ActivityTrackingService Service => new(
        _repo.Object, _permissions.Object, _tasks.Object);

    [Fact]
    public async Task StartTracking_RejectsMissingPermission()
    {
        _permissions.Setup(p => p.IsPermissionGrantedAsync(
            1, PermissionType.ActivityTracking))
            .ReturnsAsync(false);

        await using var service = Service;

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.StartTrackingAsync(1));

        Assert.False(service.IsTracking);
        _repo.VerifyNoOtherCalls();
        _tasks.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task StartTracking_RejectsInvalidUser()
    {
        await using var service = Service;

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.StartTrackingAsync(0));

        _permissions.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetActivities_ReturnsUserRecords()
    {
        var records = new List<ActivityRecord>
        {
            new() { UserID = 1, ApplicationName = "Chrome" }
        };

        _repo.Setup(r => r.GetByUserIdAsync(1))
            .ReturnsAsync(records);

        await using var service = Service;

        Assert.Same(records,
            await service.GetActivitiesAsync(1));
    }

    [Fact]
    public async Task GetActivitiesByDate_RejectsInvalidRange()
    {
        await using var service = Service;

        var start = new DateTime(2026, 12, 9);

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.GetActivitiesByDateAsync(
                1, start, start.AddDays(-1)));

        _repo.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetActivitiesByDate_ForwardsValidRange()
    {
        var start = new DateTime(2026, 12, 9);
        var end = start.AddDays(1);

        var records = new List<ActivityRecord>();

        _repo.Setup(r => r.GetByDateRangeAsync(1, start, end))
            .ReturnsAsync(records);

        await using var service = Service;

        Assert.Same(records,
            await service.GetActivitiesByDateAsync(1, start, end));

        _repo.Verify(r => r.GetByDateRangeAsync(1, start, end),
            Times.Once);
    }
}
