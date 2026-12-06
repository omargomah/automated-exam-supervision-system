using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Persistence.Seeding
{
    public static class DatabaseSeedingExtensions
    {
        public static async Task SeedDevelopmentDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
        {
            using var scope = services.CreateScope();
            var seeder = scope.ServiceProvider.GetRequiredService<DevDatabaseSeeder>();
            await seeder.SeedAsync(cancellationToken);
        }
    }
}
