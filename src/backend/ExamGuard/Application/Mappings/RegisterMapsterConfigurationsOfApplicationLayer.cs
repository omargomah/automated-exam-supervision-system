using Application.Auth.CreateUserCommand;
using Application.ProctorCommandsAndQueries.Queries.GetAllProctors;
using Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions;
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
            TypeAdapterConfig<ApplicationUser, CreateUserCommandResponse>
            .NewConfig()
            .Map(dest => dest.Email, src => src.Email)
            .Map(dest => dest.FName, src => src.FName)
            .Map(dest => dest.LName, src => src.LName)
            .Map(dest => dest.UserRole, "UserRole");

            TypeAdapterConfig<ApplicationUser, GetAllProctorResponse>
                .NewConfig()
                .Map(dest => dest.Id, src => src.Id)
                .Map(dest => dest.Email, src => src.Email)
                .Map(dest => dest.Name, src => $"{src.FName} {src.LName}");

            TypeAdapterConfig<ExamSession, GetProctorActiveExamSessionsResponse>
                .NewConfig()
                .Map(dest => dest.ExamSessionId, src => src.Id)
                .Map(dest => dest.SessionTitle, src => src.Title)
                .Map(dest => dest.ClassroomName, src => src.Classroom.Name)
                .Map(dest => dest.NumberOfStudents, src => src.ExamSeatAssignments.Count)
                .Map(dest => dest.NumberOfAlerts, src => src.AlertEvents.Count(x => x.Status == AlertStatus.Pending));
           
        }
    }
}
