using Domain.Entities;
using Infrastructure.Persistence.Data;

namespace Infrastructure.Persistence.Seeding
{
    internal static class StudentSeeder
    {
        public static async Task<List<Student>> SeedAsync(
            ApplicationDbContext dbContext,
            Random random,
            CancellationToken cancellationToken)
        {
            const int studentCount = 100;
            var students = new List<Student>(studentCount);

            for (int i = 0; i < studentCount; i++)
            {
                string firstName = SeedDataConstants.EgyptianFirstNames[random.Next(SeedDataConstants.EgyptianFirstNames.Length)];
                string lastName = SeedDataConstants.EgyptianLastNames[random.Next(SeedDataConstants.EgyptianLastNames.Length)];

                int year = 2022 + (i % 4);
                string studentCode = $"{year}{(i + 1):D4}";
                string publicId = $"examguard/students/seed_{studentCode}";
                string imageUrl = $"https://storage.examguard.test/media/{publicId}.jpg";

                var studentResult = Student.Create(firstName, lastName, studentCode, imageUrl, publicId);
                if (studentResult.IsFail)
                {
                    throw new InvalidOperationException(
                        $"Failed to create seeded student '{studentCode}': {studentResult.Error!.Code}");
                }

                dbContext.Students.Add(studentResult.Value!);
                students.Add(studentResult.Value!);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            return students;
        }
    }
}
