using System.Security.Claims;
using API.Controllers;
using API.Requests;
using Api.UnitTests.Common;
using Application.AlertCommandsAndQueries.Commands.ReviewAlert;
using Application.AlertCommandsAndQueries.Queries.GetAlertDetails;
using Application.ProctorCommandsAndQueries.Queries.GetProctorPendingAlerts;
using Domain.Enums;
using Domain.Shared;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Api.UnitTests.Controllers;

[Collection(MapsterCollection.Name)]
public class AlertsControllerTests
{
    public AlertsControllerTests(MapsterTestFixture _) { }

    private static AlertsController CreateController(IMediator mediator, Guid? userId = null)
    {
        var controller = new AlertsController(mediator);
        var identity = userId.HasValue
            ? new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString())])
            : new ClaimsIdentity();
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
        return controller;
    }

    [Fact]
    public async Task GetAlertDetails_ReturnsOkWithMediatorResult()
    {
        var mediator = Substitute.For<IMediator>();
        var alertId = Guid.NewGuid();
        var expected = Result.Success(new GetAlertDetailsResponse("CameraAlert", new object()));
        mediator.Send(Arg.Is<GetAlertDetailsQuery>(q => q.AlertId == alertId), Arg.Any<CancellationToken>()).Returns(expected);

        var action = await CreateController(mediator).GetAlertDetails(alertId);

        action.Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(expected);
    }

    [Fact]
    public async Task UpdateAlertStatus_MapsErrorsToConflictAndBadRequestAndSuccessToOk()
    {
        var mediator = Substitute.For<IMediator>();
        var alertId = Guid.NewGuid();
        var proctorId = Guid.NewGuid();
        var req = new UpdateAlertStatusRequest(AlertStatus.Confirmed, "note");
        var controller = CreateController(mediator, proctorId);

        mediator.Send(Arg.Any<ReviewAlertCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success());
        (await controller.UpdateAlertStatus(alertId, req)).Result.Should().BeOfType<OkObjectResult>();

        mediator.Send(Arg.Any<ReviewAlertCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Failure(Error.Create("ReviewAlert.AlreadyReviewed", "dup")));
        (await controller.UpdateAlertStatus(alertId, req)).Result.Should().BeOfType<ConflictObjectResult>();

        mediator.Send(Arg.Any<ReviewAlertCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Failure(Error.Create("Other", "bad")));
        (await controller.UpdateAlertStatus(alertId, req)).Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task GetMyPendingAlerts_DispatchesQueryWithProctorIdFromClaims()
    {
        var mediator = Substitute.For<IMediator>();
        var proctorId = Guid.NewGuid();
        var page = PaginateList<GetProctorPendingAlertsResponse>.CreateAsync([], 0, 1, 10);
        mediator.Send(Arg.Is<GetProctorPendingAlertsQuery>(q => q.ProctorId == proctorId), Arg.Any<CancellationToken>()).Returns(page);

        var result = await CreateController(mediator, proctorId).GetMyPendingAlerts(new GetProctorPendingAlertsRequest());

        result.Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(page);
    }
}
