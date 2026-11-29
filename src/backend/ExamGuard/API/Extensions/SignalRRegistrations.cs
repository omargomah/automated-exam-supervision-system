using API.Services;
using Application.IServices;

namespace API.Extensions
{
    public static class SignalRRegistrations
    {
        public static IServiceCollection AddApiSignalR(this IServiceCollection services)
        {
            services.AddSignalR();
            services.AddScoped<IAlertNotifier, SignalRAlertNotifier>();

            return services;
        }
    }
}
