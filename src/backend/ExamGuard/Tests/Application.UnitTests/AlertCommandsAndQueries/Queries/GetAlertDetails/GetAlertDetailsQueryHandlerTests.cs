using Application.AlertCommandsAndQueries.Queries.GetAlertDetails;
using Domain.Entities;
using Domain.Interfaces.IRepositories;
using FluentAssertions;
using NSubstitute;

namespace Application.UnitTests.AlertCommandsAndQueries.Queries.GetAlertDetails;

public class GetAlertDetailsQueryHandlerTests
{
    [Fact]
    public async Task Handle_WhenCameraAlertFound_ReturnsCameraDetailsWithoutQueryingTelemetry()
    {
        using var cts = new CancellationTokenSource();
        var cameraRepo = Substitute.For<ICameraAlertRepository>();
        var telemetryRepo = Substitute.For<ITelemetryAlertRepository>();
        var dto = new CameraAlertDetailsDto(Guid.NewGuid(), Guid.NewGuid(), "Ali", "img", "vid", "Hall A", 90m, "LookingAway", DateTime.UtcNow);
        cameraRepo.GetCameraAlertByIdAsync<CameraAlertDetailsDto>(dto.AlertId, cts.Token).Returns(dto);

        var result = await new GetAlertDetailsQueryHandler(cameraRepo, telemetryRepo)
            .Handle(new GetAlertDetailsQuery(dto.AlertId), cts.Token);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Type.Should().Be(nameof(CameraAlert));
        result.Value.Data.Should().Be(dto);
        await telemetryRepo.DidNotReceive().GetTelemetryAlertByIdAsync<TelemetryAlertDetailsDto>(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenCameraAlertNotFound_ReturnsTelemetryDetails()
    {
        using var cts = new CancellationTokenSource();
        var cameraRepo = Substitute.For<ICameraAlertRepository>();
        var telemetryRepo = Substitute.For<ITelemetryAlertRepository>();
        var id = Guid.NewGuid();
        var dto = new TelemetryAlertDetailsDto(id, Guid.NewGuid(), "Hall B", 80m, "RfSpike", DateTime.UtcNow, 1m, 0.2m, 2, 1);
        cameraRepo.GetCameraAlertByIdAsync<CameraAlertDetailsDto>(id, cts.Token).Returns((CameraAlertDetailsDto?)null);
        telemetryRepo.GetTelemetryAlertByIdAsync<TelemetryAlertDetailsDto>(id, cts.Token).Returns(dto);

        var result = await new GetAlertDetailsQueryHandler(cameraRepo, telemetryRepo)
            .Handle(new GetAlertDetailsQuery(id), cts.Token);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Type.Should().Be(nameof(TelemetryAlert));
        result.Value.Data.Should().Be(dto);
    }
}
