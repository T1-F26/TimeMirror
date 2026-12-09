using Xunit;
using Moq;
using TimeMirror.Core.Models;
using TimeMirror.Core.Services;
using TimeMirror.Core.Interfaces.Repositories;

namespace TimeMirror.UnitTests;

public class AgendaServiceTests
{
    private readonly Mock<IAgendaRepository> _repo = new();

    [Fact]
    public void GetAgenda_ReturnsRequestedAgenda()
    {
        var agenda = new Agenda { AgendaID = 1 };

        _repo.Setup(r => r.GetByUserId(1))
             .Returns(agenda);

        var service = new AgendaService(_repo.Object);

        Assert.Same(agenda, service.GetAgenda(1));
        _repo.Verify(r => r.GetByUserId(1), Times.Once);
    }

    [Fact]
    public void GetAgenda_ReturnsNullWhenMissing()
    {
        var service = new AgendaService(_repo.Object);

        Assert.Null(service.GetAgenda(1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void GetAgenda_RejectsInvalidUser(int userId)
    {
        var service = new AgendaService(_repo.Object);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => service.GetAgenda(userId));

        _repo.VerifyNoOtherCalls();
    }
}
