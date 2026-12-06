using Application.IServices;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Infrastructure.Identity;
using Infrastructure.Options;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Repositories;
using Infrastructure.Persistence.Seeding;
using Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace Infrastructure
{
    public static class InfrastructureRegisteration
    {
        public static IServiceCollection AddInfrastructureRegisteration(this IServiceCollection services , IConfiguration configuration)
        {
            services.AddDbContext<ApplicationDbContext>(options => 
            {
                options.UseSqlServer(configuration.GetConnectionString("Default"));
            });


            services.AddIdentityCore<AppUser>(options =>
            {
                // Password settings
                options.Password.RequiredLength = 8;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = true;

                // User settings
                options.User.RequireUniqueEmail = true;

                // Lockout settings
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.AllowedForNewUsers = true;

                // Sign-in settings
                options.SignIn.RequireConfirmedEmail = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

            #region Email Service Registeration  

            services.AddScoped<IEmailService, EmailService>();
            services.Configure<EmailOptions>(configuration.GetSection(nameof(EmailOptions)));

            #endregion

            #region Cloudinary Service Registeration

            services.AddScoped<ICloudinaryService, CloudinaryService>();
            services.Configure<CloudinaryOptions>(configuration.GetSection(nameof(CloudinaryOptions)));

            #endregion
            
            #region Auth Registeration
            services.AddScoped<IIdentityService,IdentityService>();
            services.Configure<JwtOptions>(configuration.GetSection(nameof(JwtOptions)));
            JwtOptions jwtConfiguration = configuration
            .GetSection(nameof(JwtOptions))
            .Get<JwtOptions>()!;
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters()
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtConfiguration.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtConfiguration.Audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    RequireExpirationTime = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtConfiguration.SecretKey))
                };
            });
            #endregion

            #region Repository Registeration
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
            services.AddScoped<IApplicationUserRepository, ApplicationUserRepository>();
            services.AddScoped<IClassroomRepository, ClassroomRepository>();
            services.AddScoped<ISeatRepository, SeatRepository>();
            services.AddScoped<IDeviceRepository, DeviceRepository>();
            services.AddScoped<ICameraRepository, CameraRepository>();
            services.AddScoped<ITelemetryNodeRepository, TelemetryNodeRepository>();
            services.AddScoped<IStudentRepository, StudentRepository>();
            services.AddScoped<IExamSessionRepository, ExamSessionRepository>();
            services.AddScoped<IExamSeatAssignmentRepository, ExamSeatAssignmentRepository>();
            services.AddScoped<IAlertEventRepository, AlertEventRepository>();
            services.AddScoped<ICameraAlertRepository, CameraAlertRepository>();
            services.AddScoped<ITelemetryAlertRepository, TelemetryAlertRepository>();
            services.AddScoped<IAuditLogRepository, AuditLogRepository>();

            #endregion

            services.AddScoped<DevDatabaseSeeder>();

            return services;
        }
    }
}
