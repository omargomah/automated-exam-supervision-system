using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence.Data;

namespace Infrastructure.Persistence.Seeding
{
    internal sealed record SeededExamSessionInfo(
        ExamSession Session,
        SeededClassroomInfo ClassroomInfo,
        List<ApplicationUser> AssignedProctors,
        List<Student> AssignedStudents);

    internal static class ExamSessionSeeder
    {
        public static async Task<(List<SeededExamSessionInfo> Sessions, int SeatAssignmentCount)> SeedAsync(
            ApplicationDbContext dbContext,
            List<SeededClassroomInfo> classrooms,
            SeededUsersResult users,
            List<Student> students,
            Random random,
            DateTime utcNow,
            CancellationToken cancellationToken)
        {
            const int totalSessions = 40;
            // 4 Active + 2 Paused + 26 Completed + 8 Scheduled = 40
            var targetStatuses = new List<ExamSessionStatus>(totalSessions);
            targetStatuses.AddRange(Enumerable.Repeat(ExamSessionStatus.Active, 4));
            targetStatuses.AddRange(Enumerable.Repeat(ExamSessionStatus.Paused, 2));
            targetStatuses.AddRange(Enumerable.Repeat(ExamSessionStatus.Completed, 26));
            targetStatuses.AddRange(Enumerable.Repeat(ExamSessionStatus.Scheduled, 8));

            var classroomIntervals = classrooms.ToDictionary(c => c.Classroom.Id, _ => new List<(DateTime Start, DateTime End)>());
            var studentIntervals = students.ToDictionary(s => s.Id, _ => new List<(DateTime Start, DateTime End)>());

            var sessionInfos = new List<SeededExamSessionInfo>(totalSessions);
            int totalSeatAssignments = 0;

            for (int i = 0; i < totalSessions; i++)
            {
                ExamSessionStatus targetStatus = targetStatuses[i];
                SeededClassroomInfo classroomInfo;
                DateTime startTime;
                DateTime endTime;

                if (targetStatus is ExamSessionStatus.Active or ExamSessionStatus.Paused)
                {
                    // Place each ongoing session in a distinct classroom (indices 0..5) so they never overlap.
                    classroomInfo = classrooms[i];
                    startTime = utcNow.AddMinutes(-random.Next(20, 65));
                    endTime = utcNow.AddMinutes(random.Next(35, 115));
                }
                else
                {
                    (classroomInfo, startTime, endTime) = FindNonOverlappingSlot(
                        classrooms,
                        classroomIntervals,
                        targetStatus,
                        random,
                        utcNow);
                }

                classroomIntervals[classroomInfo.Classroom.Id].Add((startTime, endTime));

                string course = SeedDataConstants.CourseTitles[i % SeedDataConstants.CourseTitles.Length];
                string examType = SeedDataConstants.ExamTypes[(i + random.Next(SeedDataConstants.ExamTypes.Length)) % SeedDataConstants.ExamTypes.Length];
                string title = $"{course} - {examType}";

                var supervisor = users.Supervisors[i % users.Supervisors.Count];
                string staffEmail = $"staff.{classroomInfo.Classroom.Name.ToLowerInvariant().Replace(" ", "").Replace("-", "")}@{SeedDataConstants.EmailDomain}";

                var sessionResult = ExamSession.Create(
                    title: title,
                    startTime: startTime,
                    endTime: endTime,
                    createdById: supervisor.Id,
                    classroomId: classroomInfo.Classroom.Id,
                    classroomStaffEmail: staffEmail);

                if (sessionResult.IsFail)
                {
                    throw new InvalidOperationException(
                        $"Failed to create seeded ExamSession '{title}': {sessionResult.Error!.Code}");
                }

                var session = sessionResult.Value!;

                switch (targetStatus)
                {
                    case ExamSessionStatus.Active:
                        session.Start();
                        break;
                    case ExamSessionStatus.Paused:
                        session.Start();
                        session.Pause();
                        break;
                    case ExamSessionStatus.Completed:
                        session.Complete();
                        break;
                }

                dbContext.ExamSessions.Add(session);

                // Assign non-overlapping students to distinct seats of this classroom
                int desiredStudents = random.Next(15, classroomInfo.Classroom.Capacity + 1);
                var eligibleStudents = students
                    .Where(s => !Overlaps(studentIntervals[s.Id], startTime, endTime))
                    .OrderBy(s => studentIntervals[s.Id].Count) // ensure every student gets at least 1 session
                    .ThenBy(_ => random.Next())
                    .Take(desiredStudents)
                    .ToList();

                var shuffledSeats = classroomInfo.Seats.OrderBy(_ => random.Next()).ToList();
                var assignedStudents = new List<Student>(eligibleStudents.Count);

                for (int sIdx = 0; sIdx < eligibleStudents.Count; sIdx++)
                {
                    var student = eligibleStudents[sIdx];
                    var seat = shuffledSeats[sIdx];

                    var assignmentResult = ExamSeatAssignment.Create(session.Id, student.Id, seat.Id);
                    if (assignmentResult.IsFail)
                    {
                        throw new InvalidOperationException(
                            $"Failed to create ExamSeatAssignment: {assignmentResult.Error!.Code}");
                    }

                    dbContext.ExamSeatAssignments.Add(assignmentResult.Value!);
                    studentIntervals[student.Id].Add((startTime, endTime));
                    assignedStudents.Add(student);
                    totalSeatAssignments++;
                }

                sessionInfos.Add(new SeededExamSessionInfo(session, classroomInfo, new List<ApplicationUser>(), assignedStudents));
            }

            // Assign all 30 proctors via ApplicationUser.ExamSessionId (1:N in current schema):
            // 2 per Active (8) + 2 per Paused (4) + 1 per first 18 Completed (18) = 30.
            int proctorIndex = 0;
            for (int i = 0; i < sessionInfos.Count && proctorIndex < users.Proctors.Count; i++)
            {
                var info = sessionInfos[i];
                int proctorsNeeded = info.Session.Status switch
                {
                    ExamSessionStatus.Active => 2,
                    ExamSessionStatus.Paused => 2,
                    ExamSessionStatus.Completed when proctorIndex < users.Proctors.Count => 1,
                    _ => 0
                };

                for (int p = 0; p < proctorsNeeded && proctorIndex < users.Proctors.Count; p++)
                {
                    var proctor = users.Proctors[proctorIndex++];
                    dbContext.Entry(proctor).Property(nameof(ApplicationUser.ExamSessionId)).CurrentValue = info.Session.Id;
                    info.AssignedProctors.Add(proctor);
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            return (sessionInfos, totalSeatAssignments);
        }

        private static (SeededClassroomInfo ClassroomInfo, DateTime Start, DateTime End) FindNonOverlappingSlot(
            List<SeededClassroomInfo> classrooms,
            Dictionary<Guid, List<(DateTime Start, DateTime End)>> classroomIntervals,
            ExamSessionStatus status,
            Random random,
            DateTime utcNow)
        {
            for (int attempt = 0; attempt < 200; attempt++)
            {
                var classroomInfo = classrooms[random.Next(classrooms.Count)];
                int durationMinutes = random.Next(60, 181);

                DateTime startTime;
                if (status == ExamSessionStatus.Completed)
                {
                    int daysAgo = random.Next(1, 30);
                    int hour = random.Next(8, 17);
                    startTime = utcNow.Date.AddDays(-daysAgo).AddHours(hour);
                }
                else // Scheduled
                {
                    int daysAhead = random.Next(1, 15);
                    int hour = random.Next(8, 17);
                    startTime = utcNow.Date.AddDays(daysAhead).AddHours(hour);
                }

                DateTime endTime = startTime.AddMinutes(durationMinutes);

                if (!Overlaps(classroomIntervals[classroomInfo.Classroom.Id], startTime, endTime))
                {
                    return (classroomInfo, startTime, endTime);
                }
            }

            throw new InvalidOperationException("Unable to find a non-overlapping classroom slot for seeded ExamSession.");
        }

        private static bool Overlaps(List<(DateTime Start, DateTime End)> intervals, DateTime start, DateTime end)
        {
            foreach (var existing in intervals)
            {
                if (start < existing.End && end > existing.Start)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
