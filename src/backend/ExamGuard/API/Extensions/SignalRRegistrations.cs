using API.Hubs;
using API.Services;
using Application.IServices;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace API.Extensions
{
    public static class SignalRRegistrations
    {
        public static IServiceCollection AddApiSignalR(this IServiceCollection services)
        {
            services.AddSignalR();
            services.AddScoped<IAlertNotifier, SignalRAlertNotifier>();
            services.AddScoped<IExamSessionNotifier, SignalRExamSessionNotifier>();

            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.Events ??= new JwtBearerEvents();
                var existingOnMessageReceived = options.Events.OnMessageReceived;

                options.Events.OnMessageReceived = async context =>
                {
                    if (existingOnMessageReceived is not null)
                    {
                        await existingOnMessageReceived(context);
                    }

                    if (string.IsNullOrEmpty(context.Token))
                    {
                        var accessToken = context.Request.Query["access_token"];
                        var path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken) &&
                            (path.StartsWithSegments(AlertHubConstants.HubRoute) ||
                             path.StartsWithSegments(ExamSessionHubConstants.HubRoute)))
                        {
                            context.Token = accessToken;
                        }
                    }
                };
            });

            return services;
        }
    }
}
