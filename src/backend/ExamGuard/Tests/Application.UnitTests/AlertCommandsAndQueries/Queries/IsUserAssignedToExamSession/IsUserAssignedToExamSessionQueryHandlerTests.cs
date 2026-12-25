using Application.AlertCommandsAndQueries.Queries.IsUserAssignedToExamSession;
using Domain.Interfaces.IRepositories;
using FluentAssertions;
using NSubstitute;

namespace Application.UnitTests.AlertCommandsAndQueries.Queries.IsUserAssignedToExamSession;

public class IsUserAssignedToExamSessionQueryHandlerTests
{
    [Fact]
    public async Task Handle_WhenAdmin_ReturnsTrueWithoutQueryingRepository()
    {
        var repo = Substitute.For<IExamSessionRepository>();

        var result = await new IsUserAssignedToExamSessionQueryHandler(repo)
            .Handle(new IsUserAssignedToExamSessionQuery(Guid.NewGuid(), Guid.NewGuid(), true), CancellationToken.None);

        result.Should().BeTrue();
        await repo.DidNotReceive().IsUserAssignedToSessionAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Handle_WhenNotAdmin_DelegatesToRepository(bool assigned)
    {
        using var cts = new CancellationTokenSource();
        var repo = Substitute.For<IExamSessionRepository>();
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        repo.IsUserAssignedToSessionAsync(userId, sessionId, cts.Token).Returns(assigned);

        var result = await new IsUserAssignedToExamSessionQueryHandler(repo)
            .Handle(new IsUserAssignedToExamSessionQuery(userId, sessionId, false), cts.Token);

        result.Should().Be(assigned);
    }
}
