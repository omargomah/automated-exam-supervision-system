using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence.Data;

namespace Infrastructure.Persistence.Seeding
{
    internal static class AlertSeeder
    {
        public static async Task<(int CameraAlertCount, int TelemetryAlertCount)> SeedAsync(
            ApplicationDbContext dbContext,
            List<SeededExamSessionInfo> sessions,
            SeededDevicesResult devices,
            Random random,
            DateTime utcNow,
            CancellationToken cancellationToken)
        {
            // Only Active, Paused, or Completed sessions that have assigned proctors (so reviewed alerts have a valid session proctor).
            var eligibleSessions = sessions
                .Where(s => s.Session.Status != ExamSessionStatus.Scheduled
                            && s.AssignedProctors.Count > 0
                            && s.AssignedStudents.Count > 0)
                .ToList();

            var weights = eligibleSessions
                .Select(s => s.Session.Status is ExamSessionStatus.Active or ExamSessionStatus.Paused
                    ? random.Next(8, 16)
                    : random.Next(2, 14))
                .ToArray();

            var cameraSessionIndices = DistributeIndices(150, weights, eligibleSessions.Count, random);
            var telemetrySessionIndices = DistributeIndices(150, weights, eligibleSessions.Count, random);

            int cameraCount = 0;
            foreach (int sessionIdx in cameraSessionIndices)
            {
                var info = eligibleSessions[sessionIdx];
                var camera = devices.CameraByClassroomId[info.ClassroomInfo.Classroom.Id];
                var student = info.AssignedStudents[random.Next(info.AssignedStudents.Count)];

                VideoAlertType alertType = PickVideoAlertType(random);
                decimal confidence = Math.Round((decimal)(55.0 + random.NextDouble() * 44.5), 2);

                Guid alertId = Guid.NewGuid();
                string publicId = $"examguard/alerts/cam_{alertId:N}";
                string mediaUrl = $"https://storage.examguard.test/media/{publicId}.jpg";

                var alertResult = CameraAlert.Create(
                    deviceId: camera.Id,
                    studentId: student.Id,
                    examSessionId: info.Session.Id,
                    videoAlertType: alertType,
                    confidenceScore: confidence,
                    mediaUrl: mediaUrl,
                    mediaPublicId: publicId,
                    id: alertId);

                if (alertResult.IsFail)
                {
                    throw new InvalidOperationException(
                        $"Failed to create seeded CameraAlert: {alertResult.Error!.Code}");
                }

                var alert = alertResult.Value!;
                ApplyTimestampsAndReview(dbContext, alert, info, random, utcNow);

                dbContext.CameraAlerts.Add(alert);
                cameraCount++;
            }

            int telemetryCount = 0;
            foreach (int sessionIdx in telemetrySessionIndices)
            {
                var info = eligibleSessions[sessionIdx];
                var node = devices.NodeByClassroomId[info.ClassroomInfo.Classroom.Id];

                TelemetryAlertType alertType = PickTelemetryAlertType(random);
                decimal confidence = Math.Round((decimal)(55.0 + random.NextDouble() * 44.5), 2);
                (decimal rfLevel, decimal soundLevel, bool isSpike) = GenerateTelemetryLevels(alertType, random);

                int? bleCount = random.NextDouble() < 0.85 ? random.Next(1, 9) : null;
                int? apCount = random.NextDouble() < 0.80 ? random.Next(0, 4) : null;

                var alertResult = TelemetryAlert.Create(
                    deviceId: node.Id,
                    examSessionId: info.Session.Id,
                    telemetryAlertType: alertType,
                    confidenceScore: confidence,
                    rfLevel: rfLevel,
                    soundLevel: soundLevel,
                    isSpike: isSpike,
                    bleDeviceCount: bleCount,
                    suspiciousApCount: apCount);

                if (alertResult.IsFail)
                {
                    throw new InvalidOperationException(
                        $"Failed to create seeded TelemetryAlert: {alertResult.Error!.Code}");
                }

                var alert = alertResult.Value!;
                ApplyTimestampsAndReview(dbContext, alert, info, random, utcNow);

                dbContext.TelemetryAlerts.Add(alert);
                telemetryCount++;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            return (cameraCount, telemetryCount);
        }

        private static List<int> DistributeIndices(int totalItems, int[] weights, int bucketCount, Random random)
        {
            var indices = new List<int>(totalItems);

            // Guarantee every eligible session gets at least 2 alerts of each type
            for (int i = 0; i < bucketCount && indices.Count < totalItems; i++)
            {
                indices.Add(i);
                if (indices.Count < totalItems)
                {
                    indices.Add(i);
                }
            }

            int totalWeight = weights.Sum();
            while (indices.Count < totalItems)
            {
                int roll = random.Next(totalWeight);
                int cumulative = 0;
                for (int i = 0; i < bucketCount; i++)
                {
                    cumulative += weights[i];
                    if (roll < cumulative)
                    {
                        indices.Add(i);
                        break;
                    }
                }
            }

            return indices;
        }

        private static void ApplyTimestampsAndReview(
            ApplicationDbContext dbContext,
            AlertEvent alert,
            SeededExamSessionInfo info,
            Random random,
            DateTime utcNow)
        {
            DateTime windowStart = info.Session.StartTime.AddMinutes(2);
            DateTime windowEnd = info.Session.Status == ExamSessionStatus.Completed
                ? info.Session.EndTime.AddMinutes(-1)
                : (utcNow < info.Session.EndTime ? utcNow : info.Session.EndTime.AddMinutes(-1));

            if (windowEnd <= windowStart)
            {
                windowStart = info.Session.StartTime;
                windowEnd = utcNow < info.Session.EndTime ? utcNow : info.Session.EndTime;
            }

            double spanSeconds = Math.Max(60, (windowEnd - windowStart).TotalSeconds);
            DateTime createdAt = windowStart.AddSeconds(random.NextDouble() * spanSeconds);

            dbContext.Entry(alert).Property(nameof(AlertEvent.CreatedAt)).CurrentValue = createdAt;

            // Active/Paused: mostly Pending (65% Pending); Completed: mostly reviewed (85% reviewed)
            bool shouldReview = info.Session.Status == ExamSessionStatus.Completed
                ? random.NextDouble() < 0.85
                : random.NextDouble() < 0.35;

            if (!shouldReview)
            {
                return;
            }

            var reviewer = info.AssignedProctors[random.Next(info.AssignedProctors.Count)];
            AlertStatus reviewStatus = random.NextDouble() < 0.65
                ? AlertStatus.Confirmed
                : AlertStatus.Rejected;

            string? note = random.NextDouble() < 0.80
                ? (reviewStatus == AlertStatus.Confirmed
                    ? SeedDataConstants.ConfirmedReviewerNotes[random.Next(SeedDataConstants.ConfirmedReviewerNotes.Length)]
                    : SeedDataConstants.RejectedReviewerNotes[random.Next(SeedDataConstants.RejectedReviewerNotes.Length)])
                : null;

            var reviewResult = alert.Review(reviewer.Id, reviewStatus, note);
            if (reviewResult.IsFail)
            {
                throw new InvalidOperationException(
                    $"Failed to review seeded alert: {reviewResult.Error!.Code}");
            }

            DateTime maxReviewTime = info.Session.Status == ExamSessionStatus.Completed
                ? info.Session.EndTime.AddMinutes(30)
                : utcNow;

            if (maxReviewTime <= createdAt)
            {
                maxReviewTime = createdAt.AddMinutes(5);
            }

            double reviewSpanSeconds = Math.Max(30, Math.Min(1800, (maxReviewTime - createdAt).TotalSeconds));
            DateTime reviewedAt = createdAt.AddSeconds(random.Next(15, (int)reviewSpanSeconds + 1));
            dbContext.Entry(alert).Property(nameof(AlertEvent.ReviewedAt)).CurrentValue = reviewedAt;
        }

        private static VideoAlertType PickVideoAlertType(Random random)
        {
            double roll = random.NextDouble();
            return roll switch
            {
                < 0.45 => VideoAlertType.LookingAway,
                < 0.72 => VideoAlertType.PhoneDetected,
                < 0.88 => VideoAlertType.MultipleFaces,
                _ => VideoAlertType.MissingPerson
            };
        }

        private static TelemetryAlertType PickTelemetryAlertType(Random random)
        {
            double roll = random.NextDouble();
            return roll switch
            {
                < 0.45 => TelemetryAlertType.RfSpike,
                < 0.80 => TelemetryAlertType.AcousticAnomaly,
                _ => TelemetryAlertType.FusedRisk
            };
        }

        private static (decimal RfLevel, decimal SoundLevel, bool IsSpike) GenerateTelemetryLevels(
            TelemetryAlertType type,
            Random random)
        {
            return type switch
            {
                TelemetryAlertType.RfSpike => (
                    NextVoltage(random, 2.20, 3.25),
                    NextVoltage(random, 0.25, 1.45),
                    true),
                TelemetryAlertType.AcousticAnomaly => (
                    NextVoltage(random, 0.20, 1.30),
                    NextVoltage(random, 2.10, 3.25),
                    false),
                _ => (
                    NextVoltage(random, 2.00, 3.25),
                    NextVoltage(random, 2.00, 3.25),
                    true)
            };
        }

        private static decimal NextVoltage(Random random, double min, double max)
        {
            double value = min + random.NextDouble() * (max - min);
            return Math.Round((decimal)value, 4, MidpointRounding.AwayFromZero);
        }
    }
}
