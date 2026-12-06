using Domain.Entities;
using Infrastructure.Persistence.Data;

namespace Infrastructure.Persistence.Seeding
{
    internal sealed record SeededClassroomInfo(
        Classroom Classroom,
        int Rows,
        int Columns,
        List<Seat> Seats,
        Seat TopLeftSeat);

    internal static class ClassroomSeeder
    {
        public static async Task<List<SeededClassroomInfo>> SeedAsync(
            ApplicationDbContext dbContext,
            CancellationToken cancellationToken)
        {
            var result = new List<SeededClassroomInfo>(SeedDataConstants.ClassroomDefinitions.Length);

            foreach (var (name, rows, columns) in SeedDataConstants.ClassroomDefinitions)
            {
                int capacity = rows * columns;
                var classroomResult = Classroom.Create(name, capacity);
                if (classroomResult.IsFail)
                {
                    throw new InvalidOperationException(
                        $"Failed to create seeded classroom '{name}': {classroomResult.Error!.Code}");
                }

                var classroom = classroomResult.Value!;
                dbContext.Classrooms.Add(classroom);

                var seats = new List<Seat>(capacity);
                int label = 1;
                Seat? topLeftSeat = null;

                for (int y = 1; y <= rows; y++)
                {
                    for (int x = 1; x <= columns; x++)
                    {
                        var seatResult = Seat.Create(classroom.Id, x, y, label++);
                        if (seatResult.IsFail)
                        {
                            throw new InvalidOperationException(
                                $"Failed to create seeded seat ({x},{y}) in '{name}': {seatResult.Error!.Code}");
                        }

                        var seat = seatResult.Value!;
                        dbContext.Seats.Add(seat);
                        seats.Add(seat);

                        if (x == 1 && y == 1)
                        {
                            topLeftSeat = seat;
                        }
                    }
                }

                result.Add(new SeededClassroomInfo(classroom, rows, columns, seats, topLeftSeat!));
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            return result;
        }
    }
}
