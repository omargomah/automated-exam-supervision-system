using Domain.Shared;

namespace Application.TelemetryCommandsAndQueries.Commands.IngestTelemetry
{
    public static class TelemetryErrors
    {
        public static readonly Error InvalidCredentials = Error.Create(
            "Telemetry.InvalidCredentials",
            "Invalid device credentials.");

        public static readonly Error NodeInactive = Error.Create(
            "Telemetry.NodeInactive",
            "Telemetry node is inactive.");
    }
}
