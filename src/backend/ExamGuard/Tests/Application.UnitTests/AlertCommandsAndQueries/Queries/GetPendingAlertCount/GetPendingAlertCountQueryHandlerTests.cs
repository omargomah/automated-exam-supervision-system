using Application.AlertCommandsAndQueries.Queries.GetPendingAlertCount;
using Domain.Interfaces.IRepositories;
using FluentAssertions;
using NSubstitute;

namespace Application.UnitTests.AlertCommandsAndQueries.Queries.GetPendingAlertCount;

public class GetPendingAlertCountQueryHandlerTests
{
    [Fact]
    public async Task Handle_ReturnsRepositoryCountAndForwardsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        var repo = Substitute.For<IAlertEventRepository>();
        var sessionId = Guid.NewGuid();
        repo.CountPendingBySessionAsync(sessionId, cts.Token).Returns(7);

        var count = await new GetPendingAlertCountQueryHandler(repo)
            .Handle(new GetPendingAlertCountQuery(sessionId), cts.Token);

        count.Should().Be(7);
    }
}
