using System.Text.Json.Serialization;
using Domain.Enums;

namespace API.Requests
{
    public sealed record UpdateAlertStatusRequest(
        [property: JsonConverter(typeof(JsonStringEnumConverter))]
        AlertStatus Status,
        string? AlertNote = null);
}
