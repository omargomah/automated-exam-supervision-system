using System.Security.Cryptography;
using System.Text;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence.Data;

namespace Infrastructure.Persistence.Seeding
{
    internal sealed record SeededDeviceKeyInfo(
        string DeviceType,
        string ClassroomName,
        Guid DeviceId,
        DeviceStatus Status,
        string PlainApiKey);

    internal sealed record SeededDevicesResult(
        Dictionary<Guid, Camera> CameraByClassroomId,
        Dictionary<Guid, TelemetryNode> NodeByClassroomId,
        List<SeededDeviceKeyInfo> PlainKeys);

    internal static class DeviceSeeder
    {
        public static async Task<SeededDevicesResult> SeedAsync(
            ApplicationDbContext dbContext,
            List<SeededClassroomInfo> classrooms,
            Random random,
            DateTime utcNow,
            CancellationToken cancellationToken)
        {
            var cameraByClassroom = new Dictionary<Guid, Camera>();
            var nodeByClassroom = new Dictionary<Guid, TelemetryNode>();
            var plainKeys = new List<SeededDeviceKeyInfo>(classrooms.Count * 2);
            var usedHashes = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < classrooms.Count; i++)
            {
                var info = classrooms[i];
                string slug = new string(info.Classroom.Name
                    .ToUpperInvariant()
                    .Where(char.IsAsciiLetterOrDigit)
                    .ToArray());

                // Camera: 13 calibrated, 2 uncalibrated (last 2)
                DeviceStatus cameraStatus = i switch
                {
                    13 => DeviceStatus.Offline,
                    14 => DeviceStatus.Maintenance,
                    _ => DeviceStatus.Online
                };

                var (cameraPlainKey, cameraKeyHash) = GenerateUniqueApiKey(random, usedHashes);
                string cameraIp = $"192.168.10.{11 + i}";
                bool isCalibrated = i < classrooms.Count - 2;

                var cameraResult = Camera.Create(
                    classroomId: info.Classroom.Id,
                    apiKeyHash: cameraKeyHash,
                    currentIpAddress: cameraIp,
                    status: cameraStatus,
                    hostName: $"CAM-{slug}",
                    streamUrl: $"rtsp://192.168.10.{11 + i}:554/stream1",
                    gridRows: isCalibrated ? info.Rows : null,
                    gridColumns: isCalibrated ? info.Columns : null,
                    gridStartSeatId: isCalibrated ? info.TopLeftSeat.Id : null,
                    calibratedAt: isCalibrated ? utcNow.AddDays(-random.Next(5, 25)) : null);

                if (cameraResult.IsFail)
                {
                    throw new InvalidOperationException(
                        $"Failed to create seeded Camera for '{info.Classroom.Name}': {cameraResult.Error!.Code}");
                }

                var camera = cameraResult.Value!;
                if (cameraStatus != DeviceStatus.Online)
                {
                    DateTime olderLastSeen = utcNow.AddHours(-random.Next(6, 72));
                    dbContext.Entry(camera).Property(nameof(Device.LastSeenAt)).CurrentValue = olderLastSeen;
                }

                dbContext.Cameras.Add(camera);
                cameraByClassroom[info.Classroom.Id] = camera;
                plainKeys.Add(new SeededDeviceKeyInfo("Camera", info.Classroom.Name, camera.Id, cameraStatus, cameraPlainKey));

                // TelemetryNode
                DeviceStatus nodeStatus = i switch
                {
                    12 => DeviceStatus.Offline,
                    14 => DeviceStatus.Maintenance,
                    _ => DeviceStatus.Online
                };

                var (nodePlainKey, nodeKeyHash) = GenerateUniqueApiKey(random, usedHashes);
                string nodeIp = $"192.168.20.{11 + i}";
                string macAddress = $"AA:BB:CC:DD:{(i + 1) / 16:X2}:{(i + 10):X2}";
                string firmware = SeedDataConstants.FirmwareVersions[i % SeedDataConstants.FirmwareVersions.Length];

                var nodeResult = TelemetryNode.Create(
                    classroomId: info.Classroom.Id,
                    macAddress: macAddress,
                    apiKeyHash: nodeKeyHash,
                    currentIpAddress: nodeIp,
                    status: nodeStatus,
                    firmwareVersion: firmware);

                if (nodeResult.IsFail)
                {
                    throw new InvalidOperationException(
                        $"Failed to create seeded TelemetryNode for '{info.Classroom.Name}': {nodeResult.Error!.Code}");
                }

                var node = nodeResult.Value!;
                if (nodeStatus != DeviceStatus.Online)
                {
                    DateTime olderLastSeen = utcNow.AddHours(-random.Next(6, 72));
                    dbContext.Entry(node).Property(nameof(Device.LastSeenAt)).CurrentValue = olderLastSeen;
                }

                dbContext.TelemetryNodes.Add(node);
                nodeByClassroom[info.Classroom.Id] = node;
                plainKeys.Add(new SeededDeviceKeyInfo("TelemetryNode", info.Classroom.Name, node.Id, nodeStatus, nodePlainKey));
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            return new SeededDevicesResult(cameraByClassroom, nodeByClassroom, plainKeys);
        }

        private static (string PlainKey, string HashHex) GenerateUniqueApiKey(Random random, HashSet<string> usedHashes)
        {
            while (true)
            {
                byte[] bytes = new byte[24];
                random.NextBytes(bytes);
                string plainKey = $"eg_dev_{Convert.ToHexString(bytes).ToLowerInvariant()}";
                string hashHex = ComputeSha256Hex(plainKey);

                if (usedHashes.Add(hashHex))
                {
                    return (plainKey, hashHex);
                }
            }
        }

        private static string ComputeSha256Hex(string input)
        {
            byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }
    }
}
