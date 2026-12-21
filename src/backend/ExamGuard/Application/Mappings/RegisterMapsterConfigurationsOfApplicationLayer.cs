using Application.AlertCommandsAndQueries.Queries.GetAlertDetails;
using Application.Auth.CreateUserCommand;
using Application.ExamSessionCommandsAndQueries.Queries.GetAllExamSessions;
using Application.Notifications.AlertCreated;
using Application.Notifications.AlertStatusChanged;
using Application.ProctorCommandsAndQueries.Queries.GetAllProctors;
using Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions;
using Application.ProctorCommandsAndQueries.Queries.GetProctorPendingAlerts;
using Domain.Entities;
using Domain.Enums;
using Mapster;
using Microsoft.Extensions.DependencyInjection;

namespace Application.Mappings
{
    public static class RegisterMapsterConfigurationsOfApplicationLayer
    {
        public static void AddApplicationMappings(this IServiceCollection services)
        {
            // Mapping from ApplicationUser to CreateUserCommandResponse
            TypeAdapterConfig<ApplicationUser, CreateUserCommandResponse>
            .NewConfig()
            .Map(dest => dest.Email, src => src.Email)
            .Map(dest => dest.FName, src => src.FName)
            .Map(dest => dest.LName, src => src.LName)
            .Map(dest => dest.UserRole, src => (UserRole) MapContext.Current.Parameters["UserRole"]);

            // Mapping from ApplicationUser to GetAllProctorResponse
            TypeAdapterConfig<ApplicationUser, GetAllProctorResponse>
                .NewConfig()
                .Map(dest => dest.Id, src => src.Id)
                .Map(dest => dest.Email, src => src.Email)
                .Map(dest => dest.Name, src => $"{src.FName} {src.LName}");

            // Mapping from ExamSession to GetProctorActiveExamSessionsResponse
            TypeAdapterConfig<ExamSession, GetProctorActiveExamSessionsResponse>
                .NewConfig()
                .Map(dest => dest.ExamSessionId, src => src.Id)
                .Map(dest => dest.SessionTitle, src => src.Title)
                .Map(dest => dest.ClassroomName, src => src.Classroom.Name)
                .Map(dest => dest.NumberOfStudents, src => src.ExamSeatAssignments.Count)
                .Map(dest => dest.NumberOfAlerts, src => src.AlertEvents.Count(x => x.Status == AlertStatus.Pending));

            // Mapping from AlertEvent to GetProctorPendingAlertsResponse
            TypeAdapterConfig<AlertEvent, GetProctorPendingAlertsResponse>
                .NewConfig()
                .Map(dest => dest.AlertId, src => src.Id)
                .Map(dest => dest.ExamSessionId, src => src.ExamSession.Id)
                .Map(dest => dest.StudentName, src => src is CameraAlert
                    ? ((CameraAlert)src).Student.FName + " " + ((CameraAlert)src).Student.LName
                    : null)
                .Map(dest => dest.RoomName, src => src.ExamSession.Classroom.Name)
                .Map(dest => dest.ExamSessionTitle, src => src.ExamSession.Title)
                .Map(dest => dest.AlertType, src => src is CameraAlert
                    ? ((CameraAlert)src).VideoAlertType.ToString()
                    : src is TelemetryAlert
                        ? ((TelemetryAlert)src).TelemetryAlertType.ToString()
                        : string.Empty)
                .Map(dest => dest.ConfidenceScore, src => src.ConfidenceScore)
                .Map(dest => dest.CreatedAt, src => src.CreatedAt);

            // Mapping from AlertEvent to AlertNotificationDto
            TypeAdapterConfig<AlertEvent, AlertNotificationDto>
                .NewConfig()
                .Map(dest => dest.AlertId, src => src.Id)
                .Map(dest => dest.ExamSessionId, src => src.ExamSession.Id)
                .Map(dest => dest.StudentName, src => src is CameraAlert
                    ? ((CameraAlert)src).Student.FName + " " + ((CameraAlert)src).Student.LName
                    : null)
                .Map(dest => dest.RoomName, src => src.ExamSession.Classroom.Name)
                .Map(dest => dest.ExamSessionTitle, src => src.ExamSession.Title)
                .Map(dest => dest.AlertType, src => src is CameraAlert
                    ? ((CameraAlert)src).VideoAlertType.ToString()
                    : src is TelemetryAlert
                        ? ((TelemetryAlert)src).TelemetryAlertType.ToString()
                        : string.Empty)
                .Map(dest => dest.ConfidenceScore, src => src.ConfidenceScore)
                .Map(dest => dest.CreatedAt, src => src.CreatedAt);


            TypeAdapterConfig<AlertStatusChangedNotification, AlertStatusChangedDto>
                .NewConfig();

            TypeAdapterConfig<CameraAlert, CameraAlertDetailsDto>
                .NewConfig()
                .Map(dest => dest.AlertId, src => src.Id)
                .Map(dest => dest.ExamSessionId, src => src.ExamSessionId)
                .Map(dest => dest.StudentName, src => src.Student.FName + " " + src.Student.LName)
                .Map(dest => dest.StudentImageUrl, src => src.Student.ImageUrl.Url)
                .Map(dest => dest.EvidenceVideoUrl, src => src.Media.Url)
                .Map(dest => dest.ClassroomName, src => src.ExamSession.Classroom.Name)
                .Map(dest => dest.ConfidenceScore, src => src.ConfidenceScore)
                .Map(dest => dest.AlertType, src => src.VideoAlertType.ToString())
                .Map(dest => dest.CreatedAt, src => src.CreatedAt);

            TypeAdapterConfig<TelemetryAlert, TelemetryAlertDetailsDto>
                .NewConfig()
                .Map(dest => dest.AlertId, src => src.Id)
                .Map(dest => dest.ExamSessionId, src => src.ExamSessionId)
                .Map(dest => dest.ClassroomName, src => src.ExamSession.Classroom.Name)
                .Map(dest => dest.ConfidenceScore, src => src.ConfidenceScore)
                .Map(dest => dest.AlertType, src => src.TelemetryAlertType.ToString())
                .Map(dest => dest.CreatedAt, src => src.CreatedAt)
                .Map(dest => dest.RfLevel, src => src.RfLevel)
                .Map(dest => dest.SoundLevel, src => src.SoundLevel)
                .Map(dest => dest.BleDeviceCount, src => src.BleDeviceCount)
                .Map(dest => dest.SuspiciousApCount, src => src.SuspiciousApCount);

            // Mapping from ExamSession for GetAllExamSessionsResponse
            TypeAdapterConfig<ExamSession, GetAllExamSessionsResponse>
                .NewConfig()
                .Map(dest => dest.ExamSessionId, src => src.Id)
                .Map(dest => dest.ExamSessionTitle, src => src.Title)
                .Map(dest => dest.StartTime, src => src.StartTime)
                .Map(dest => dest.EndTime, src => src.EndTime)
                .Map(dest => dest.Status, src => src.Status)
                .Map(dest => dest.SupervisorName, src => $"{src.CreatedBy.FName} {src.CreatedBy.LName}")
                .Map(dest => dest.ClassroomName, src => src.Classroom.Name)
                .Map(dest => dest.ClassroomStaffEmail, src => src.ClassroomStaffEmail);

        }
    }
}
