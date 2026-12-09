using Xunit;
using Moq;
using TimeMirror.Core.Enums;
using TimeMirror.Core.Models;
using TimeMirror.Core.Services;
using TimeMirror.Core.Interfaces.Repositories;

namespace TimeMirror.UnitTests;

public class PermissionServiceTests
{
    private readonly Mock<IPermissionRepository> _repo = new();

    private PermissionService Service => new(_repo.Object);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task IsPermissionGranted_ReturnsSavedValue(bool granted)
    {
        _repo.Setup(r => r.GetByTypeAsync(
            1, PermissionType.ActivityTracking))
            .ReturnsAsync(new UserPermission
            {
                IsGranted = granted
            });

        Assert.Equal(granted,
            await Service.IsPermissionGrantedAsync(
                1, PermissionType.ActivityTracking));
    }

    [Fact]
    public async Task IsPermissionGranted_MissingPermissionReturnsFalse()
    {
        _repo.Setup(r => r.GetByTypeAsync(
            1, PermissionType.ActivityTracking))
            .ReturnsAsync((UserPermission?)null);

        Assert.False(await Service.IsPermissionGrantedAsync(
            1, PermissionType.ActivityTracking));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UpdatePermission_SavesRequestedValue(bool granted)
    {
        _repo.Setup(r => r.UpdatePermissionAsync(
            1, PermissionType.ActivityTracking, granted))
            .Returns(Task.CompletedTask);

        await Service.UpdatePermissionAsync(
            1, PermissionType.ActivityTracking, granted);

        _repo.Verify(r => r.UpdatePermissionAsync(
            1, PermissionType.ActivityTracking, granted),
            Times.Once);
    }

    [Fact]
    public async Task GetPermissions_ReturnsEmptyListWhenMissing()
    {
        _repo.Setup(r => r.GetByUserIdAsync(1))
             .ReturnsAsync(new List<UserPermission>());

        Assert.Empty(await Service.GetPermissionsAsync(1));
    }

    [Fact]
    public async Task GetPermissions_RejectsInvalidUser()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => Service.GetPermissionsAsync(0));

        _repo.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdatePermission_RejectsInvalidUser()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => Service.UpdatePermissionAsync(
                0, PermissionType.ActivityTracking, true));

        _repo.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task IsPermissionGranted_RejectsInvalidUser()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => Service.IsPermissionGrantedAsync(
                0, PermissionType.ActivityTracking));

        _repo.VerifyNoOtherCalls();
    }
}
