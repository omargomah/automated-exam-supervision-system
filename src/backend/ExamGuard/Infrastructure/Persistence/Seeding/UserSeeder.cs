using Domain.Entities;
using Domain.Enums;
using Infrastructure.Identity;
using Infrastructure.Persistence.Data;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Persistence.Seeding
{
    internal sealed record SeededUsersResult(
        List<ApplicationUser> ExamAdmins,
        List<ApplicationUser> Supervisors,
        List<ApplicationUser> Proctors,
        Dictionary<UserRole, List<string>> SampleEmailsByRole);

    internal static class UserSeeder
    {
        public static async Task<SeededUsersResult> SeedAsync(
            ApplicationDbContext dbContext,
            UserManager<AppUser> userManager,
            Random random,
            string password,
            CancellationToken cancellationToken)
        {
            var usedEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var examAdmins = new List<ApplicationUser>();
            var supervisors = new List<ApplicationUser>();
            var proctors = new List<ApplicationUser>();
            var sampleEmailsByRole = new Dictionary<UserRole, List<string>>
            {
                [UserRole.ExamAdmin] = new(),
                [UserRole.Supervisor] = new(),
                [UserRole.Proctor] = new()
            };

            await CreateUsersForRoleAsync(5, UserRole.ExamAdmin, examAdmins);
            await CreateUsersForRoleAsync(20, UserRole.Supervisor, supervisors);
            await CreateUsersForRoleAsync(30, UserRole.Proctor, proctors);

            await dbContext.SaveChangesAsync(cancellationToken);

            return new SeededUsersResult(examAdmins, supervisors, proctors, sampleEmailsByRole);

            async Task CreateUsersForRoleAsync(int count, UserRole role, List<ApplicationUser> targetList)
            {
                for (int i = 0; i < count; i++)
                {
                    var (firstName, lastName, email) = GenerateUniquePerson(random, usedEmails);

                    var appUser = new AppUser
                    {
                        Id = Guid.NewGuid(),
                        Email = email,
                        UserName = email,
                        EmailConfirmed = true
                    };

                    var createIdentityResult = await userManager.CreateAsync(appUser, password);
                    if (!createIdentityResult.Succeeded)
                    {
                        throw new InvalidOperationException(
                            $"Failed to create seeded Identity user '{email}': {string.Join(", ", createIdentityResult.Errors.Select(e => e.Description))}");
                    }

                    var addRoleResult = await userManager.AddToRoleAsync(appUser, role.ToString());
                    if (!addRoleResult.Succeeded)
                    {
                        throw new InvalidOperationException(
                            $"Failed to assign role '{role}' to '{email}': {string.Join(", ", addRoleResult.Errors.Select(e => e.Description))}");
                    }

                    var domainUserResult = ApplicationUser.Create(firstName, lastName, email, appUser.Id);
                    if (domainUserResult.IsFail)
                    {
                        throw new InvalidOperationException(
                            $"Failed to create seeded ApplicationUser '{email}': {domainUserResult.Error!.Code}");
                    }

                    dbContext.ApplicationUsers.Add(domainUserResult.Value!);
                    targetList.Add(domainUserResult.Value!);

                    if (sampleEmailsByRole[role].Count < 3)
                    {
                        sampleEmailsByRole[role].Add(email);
                    }
                }
            }
        }

        private static (string FirstName, string LastName, string Email) GenerateUniquePerson(
            Random random,
            HashSet<string> usedEmails)
        {
            string firstName = SeedDataConstants.EgyptianFirstNames[random.Next(SeedDataConstants.EgyptianFirstNames.Length)];
            string lastName = SeedDataConstants.EgyptianLastNames[random.Next(SeedDataConstants.EgyptianLastNames.Length)];

            string baseLocalPart = $"{NormalizeForEmail(firstName)}.{NormalizeForEmail(lastName)}";
            string email = $"{baseLocalPart}@{SeedDataConstants.EmailDomain}";
            int suffix = 2;

            while (!usedEmails.Add(email))
            {
                email = $"{baseLocalPart}{suffix}@{SeedDataConstants.EmailDomain}";
                suffix++;
            }

            return (firstName, lastName, email);
        }

        private static string NormalizeForEmail(string value)
        {
            return new string(value
                .ToLowerInvariant()
                .Where(char.IsAsciiLetterOrDigit)
                .ToArray());
        }
    }
}
