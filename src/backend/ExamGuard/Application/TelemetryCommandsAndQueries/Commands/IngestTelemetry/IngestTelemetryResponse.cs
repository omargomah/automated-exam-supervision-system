namespace Application.TelemetryCommandsAndQueries.Commands.IngestTelemetry
{
    public sealed record IngestTelemetryResponse(bool Received, bool AlertCreated);
}
