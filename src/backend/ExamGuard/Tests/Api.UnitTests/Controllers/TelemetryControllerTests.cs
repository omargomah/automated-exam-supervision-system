using System.Net;
using API.Controllers;
using API.Requests;
using Api.UnitTests.Common;
using Application.TelemetryCommandsAndQueries.Commands.IngestTelemetry;
using Domain.Shared;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Api.UnitTests.Controllers;

[Collection(MapsterCollection.Name)]
public class TelemetryControllerTests
{
    public TelemetryControllerTests(MapsterTestFixture _) { }

    private static TelemetryController CreateController(IMediator mediator, string ip = "192.168.1.5")
    {
        var controller = new TelemetryController(mediator, NullLogger<TelemetryController>.Instance);
        var ctx = new DefaultHttpContext();
        ctx.Connection.RemoteIpAddress = IPAddress.Parse(ip);
        controller.ControllerContext = new ControllerContext { HttpContext = ctx };
        return controller;
    }

    private static IngestTelemetryRequest Request() =>
        new(Guid.NewGuid().ToString(), "hash", 0.5, 0.2, 0.1, 1, 1.0, 2, 0, -50);

    [Fact]
    public async Task Ingest_MapsResultsTo200_401_403_400()
    {
        var mediator = Substitute.For<IMediator>();
        var controller = CreateController(mediator);

        mediator.Send(Arg.Is<IngestTelemetryCommand>(c => c.RemoteIpAddress == "192.168.1.5"), Arg.Any<CancellationToken>())
            .Returns(Result.Success(new IngestTelemetryResponse(true, true)));
        (await controller.Ingest(Request())).Should().BeOfType<OkObjectResult>();

        mediator.Send(Arg.Any<IngestTelemetryCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<IngestTelemetryResponse>(TelemetryErrors.InvalidCredentials));
        (await controller.Ingest(Request())).Should().BeOfType<UnauthorizedObjectResult>();

        mediator.Send(Arg.Any<IngestTelemetryCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<IngestTelemetryResponse>(TelemetryErrors.NodeInactive));
        (await controller.Ingest(Request())).Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);

        mediator.Send(Arg.Any<IngestTelemetryCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<IngestTelemetryResponse>(Error.Create("Other", "bad")));
        (await controller.Ingest(Request())).Should().BeOfType<BadRequestObjectResult>();
    }
}
