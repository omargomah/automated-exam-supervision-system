using Infrastructure.Identity;
using Infrastructure.Persistence.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Persistence.Seeding
{
    public class DevDatabaseSeeder
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly UserManager<AppUser> _userManager;
        private readonly IHostEnvironment _environment;
        private readonly IConfiguration _configuration;
        private readonly ILogger<DevDatabaseSeeder> _logger;

        public DevDatabaseSeeder(
            ApplicationDbContext dbContext,
            UserManager<AppUser> userManager,
            IHostEnvironment environment,
            IConfiguration configuration,
            ILogger<DevDatabaseSeeder> logger)
        {
            _dbContext = dbContext;
            _userManager = userManager;
            _environment = environment;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SeedAsync(CancellationToken cancellationToken = default)
        {
            if (!_environment.IsDevelopment())
            {
                _logger.LogInformation("Skipping development database seeding because environment is '{Environment}'.", _environment.EnvironmentName);
                return;
            }

            bool alreadySeeded =
                await _dbContext.ExamSessions.AnyAsync(cancellationToken) ||
                await _dbContext.Students.AnyAsync(cancellationToken) ||
                await _dbContext.ApplicationUsers.AnyAsync(cancellationToken);

            if (alreadySeeded)
            {
                _logger.LogInformation("Database already contains seeded data. Skipping DevDatabaseSeeder.");
                return;
            }

            var random = new Random(SeedDataConstants.RandomSeed);
            DateTime utcNow = DateTime.UtcNow;
            string devPassword = _configuration["Seed:DevPassword"] ?? SeedDataConstants.DevOnlyDefaultPassword;

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            var users = await UserSeeder.SeedAsync(_dbContext, _userManager, random, devPassword, cancellationToken);
            var classrooms = await ClassroomSeeder.SeedAsync(_dbContext, cancellationToken);
            var devices = await DeviceSeeder.SeedAsync(_dbContext, classrooms, random, utcNow, cancellationToken);
            var students = await StudentSeeder.SeedAsync(_dbContext, random, cancellationToken);
            var (sessions, seatAssignmentCount) = await ExamSessionSeeder.SeedAsync(
                _dbContext, classrooms, users, students, random, utcNow, cancellationToken);
            var (cameraAlertCount, telemetryAlertCount) = await AlertSeeder.SeedAsync(
                _dbContext, sessions, devices, random, utcNow, cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            PrintDevCredentialsAndApiKeys(devPassword, users, devices);

            int totalSeats = classrooms.Sum(c => c.Seats.Count);
            _logger.LogInformation(
                "Development database seeding completed: " +
                "ExamAdmins={ExamAdmins}, Supervisors={Supervisors}, Proctors={Proctors}, " +
                "Students={Students}, Classrooms={Classrooms}, Seats={Seats}, " +
                "Cameras={Cameras}, TelemetryNodes={TelemetryNodes}, ExamSessions={ExamSessions}, " +
                "ExamSeatAssignments={ExamSeatAssignments}, CameraAlerts={CameraAlerts}, TelemetryAlerts={TelemetryAlerts}.",
                users.ExamAdmins.Count,
                users.Supervisors.Count,
                users.Proctors.Count,
                students.Count,
                classrooms.Count,
                totalSeats,
                devices.CameraByClassroomId.Count,
                devices.NodeByClassroomId.Count,
                sessions.Count,
                seatAssignmentCount,
                cameraAlertCount,
                telemetryAlertCount);
        }

        private static void PrintDevCredentialsAndApiKeys(
            string devPassword,
            SeededUsersResult users,
            SeededDevicesResult devices)
        {
            Console.WriteLine();
            Console.WriteLine("========================================================================");
            Console.WriteLine("  EXAMGUARD DEVELOPMENT-ONLY SEEDED CREDENTIALS & DEVICE API KEYS");
            Console.WriteLine("========================================================================");
            Console.WriteLine($"  Shared Dev Password : {devPassword}");
            Console.WriteLine();

            foreach (var (role, emails) in users.SampleEmailsByRole)
            {
                Console.WriteLine($"  {role} sample accounts:");
                foreach (string email in emails)
                {
                    Console.WriteLine($"    - {email}");
                }
            }

            Console.WriteLine();
            Console.WriteLine("  Device Plain API Keys (stored as SHA-256 hashes in DB):");
            foreach (var keyInfo in devices.PlainKeys)
            {
                Console.WriteLine($"    - [{keyInfo.DeviceType,-13}] {keyInfo.ClassroomName,-22} ({keyInfo.Status,-11}) Id={keyInfo.DeviceId} Key={keyInfo.PlainApiKey}");
            }

            Console.WriteLine("========================================================================");
            Console.WriteLine();
        }
    }
}
