using API.Requests;
using Application.AlertCommandsAndQueries.Commands.ReviewAlert;
using Application.Auth.CreateUserCommand;
using Application.ExamSessionCommandsAndQueries.Commands.AddProctorToExamSession;
using Application.ExamSessionCommandsAndQueries.Commands.CreateExamSession;
using Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions;
using Application.ProctorCommandsAndQueries.Queries.GetProctorPendingAlerts;
using Application.SeatsCommadsAndQueries.Commands.AddSeatsToClassroom;
using Application.TelemetryCommandsAndQueries.Commands.IngestTelemetry;
using Domain.Enums;
using Mapster;

namespace API.Mappings
{
    public static class RegisterMapsterConfigurationsOfAPILayer
    {
        public static void AddApiMappings(this IServiceCollection services)
        {
            TypeAdapterConfig<CreateExamSessionCommandDto, CreateExamSessionCommand>
                .NewConfig()
                .Map(dest => dest.Title, src => src.Title == null ? string.Empty : src.Title.Trim())
                .Map(dest => dest.ClassroomStaffEmail, src => src.ClassroomStaffEmail == null ? string.Empty : src.ClassroomStaffEmail.Trim())
                .Map(dest => dest.SupervisorId, src => (Guid) MapContext.Current.Parameters["SupervisorId"]);

            TypeAdapterConfig<CreateUserDto, CreateUserCommand>
                .NewConfig()
                .Map(dest => dest.Email, src => src.Email.Trim())
                .Map(dest => dest.FName, src => src.FName.Trim())
                .Map(dest => dest.LName, src => src.LName.Trim())
                .Map(dest => dest.UserRole, src => (UserRole) MapContext.Current.Parameters["UserRole"])
                .Map(dest => dest.Password, src => src.Password)
                .Map(dest => dest.ConfirmPassword, src => src.ConfirmPassword);

            TypeAdapterConfig<GetProctorActiveExamSessionsRequest, GetProctorActiveExamSessionsQuery>
                .NewConfig()
                .Map(dest => dest.ProctorId, src => (Guid) MapContext.Current.Parameters["ProctorId"]);

            TypeAdapterConfig<GetProctorPendingAlertsRequest, GetProctorPendingAlertsQuery>
                .NewConfig()
                .Map(dest => dest.ProctorId, src => (Guid) MapContext.Current.Parameters["ProctorId"]);

            TypeAdapterConfig<UpdateAlertStatusRequest, ReviewAlertCommand>
                .NewConfig()
                .Map(dest => dest.AlertId, src => (Guid) MapContext.Current.Parameters["AlertId"])
                .Map(dest => dest.ReviewerId, src => (Guid) MapContext.Current.Parameters["ReviewerId"])
                .Map(dest => dest.Status, src => src.Status)
                .Map(dest => dest.ReviewerNote, src => src.AlertNote);

            TypeAdapterConfig<List<SeatDto>, AddSeatsToClassroomCommand>
                .NewConfig()
                .Map(dest => dest.ClassroomId, src => (Guid) MapContext.Current.Parameters["ClassroomId"])
                .Map(dest => dest.Seats, src => src);

            TypeAdapterConfig<AddProctorToExamSessionRequest, AddProctorToExamSessionCommand>
                .NewConfig()
                .Map(dest => dest.ExamSessionId, src => (Guid) MapContext.Current.Parameters["ExamSessionId"]);

            TypeAdapterConfig<IngestTelemetryRequest, IngestTelemetryCommand>
                .NewConfig()
                .Map(dest => dest.RemoteIpAddress, src => MapContext.Current.Parameters["RemoteIpAddress"] as string);
        }
    }
}
