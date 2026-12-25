using Application.AlertCommandsAndQueries.Queries.GetAlertsSince;
using Application.Notifications.AlertCreated;
using Domain.Interfaces.IRepositories;
using FluentAssertions;
using NSubstitute;

namespace Application.UnitTests.AlertCommandsAndQueries.Queries.GetAlertsSince;

public class GetAlertsSinceQueryHandlerTests
{
    [Theory]
    [InlineData(DateTimeKind.Utc)]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public async Task Handle_NormalizesDateTimeKindToUtcAndPassesMaxCount100(DateTimeKind kind)
    {
        using var cts = new CancellationTokenSource();
        var repo = Substitute.For<IAlertEventRepository>();
        var sessionId = Guid.NewGuid();
        var input = DateTime.SpecifyKind(new DateTime(2026, 12, 25, 10, 0, 0), kind);
        var expected = kind == DateTimeKind.Local ? input.ToUniversalTime() : DateTime.SpecifyKind(input, DateTimeKind.Utc);
        repo.GetAlertsSinceAsync<AlertNotificationDto>(sessionId, expected, 100, cts.Token)
            .Returns(Array.Empty<AlertNotificationDto>());

        var result = await new GetAlertsSinceQueryHandler(repo)
            .Handle(new GetAlertsSinceQuery(sessionId, input), cts.Token);

        result.Should().BeEmpty();
        await repo.Received(1).GetAlertsSinceAsync<AlertNotificationDto>(
            sessionId,
            Arg.Is<DateTime>(d => d.Kind == DateTimeKind.Utc && d == expected),
            100,
            cts.Token);
    }
}
