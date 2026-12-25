using Domain.Interfaces;
using Domain.Shared;

namespace Domain.Entities
{
    public class Classroom : Entity, IAggregateRoot
    {
        private readonly List<Seat> _seats = new();
        private readonly List<Device> _devices = new();
        private readonly List<ExamSession> _examSessions = new();

        private Classroom() : base(Guid.NewGuid()) { }

        private Classroom(Guid id, string name, int capacity) : base(id)
        {
            Name = name;
            Capacity = capacity;
        }

        public string Name { get; private set; } = string.Empty;
        public int Capacity { get; private set; }

        public IReadOnlyCollection<Seat> Seats => _seats.AsReadOnly();
        public IReadOnlyCollection<Device> Devices => _devices.AsReadOnly();
        public IReadOnlyCollection<ExamSession> ExamSessions => _examSessions.AsReadOnly();

        public static Result<Classroom> Create(string name, int capacity, Guid? id = null)
        {
            var validationResult = Validate(name, capacity);
            if (validationResult.IsFail)
                return Result.Failure<Classroom>(validationResult.Error!);

            return Result.Success(new Classroom(id ?? Guid.NewGuid(), validationResult.Value.Name, validationResult.Value.Capacity));
        }

        public Result Update(string name, int capacity)
        {
            var validationResult = Validate(name, capacity);
            if (validationResult.IsFail)
                return Result.Failure(validationResult.Error!);

            Name = validationResult.Value.Name;
            Capacity = validationResult.Value.Capacity;

            return Result.Success();
        }

        private static Result<(string Name, int Capacity)> Validate(string name, int capacity)
        {
            if (string.IsNullOrWhiteSpace(name))
                return Result.Failure<(string, int)>(Error.Create("Classroom.NameEmpty", "Classroom name cannot be empty."));

            name = name.Trim();

            if (name.Length > Constants.Classroom.NameMaxLength)
                return Result.Failure<(string, int)>(Error.Create(
                    "Classroom.NameTooLong",
                    $"Classroom name cannot exceed {Constants.Classroom.NameMaxLength} characters."));

            if (capacity < Constants.Classroom.MinCapacity)
                return Result.Failure<(string, int)>(Error.Create(
                    "Classroom.InvalidCapacity",
                    $"Classroom capacity must be at least {Constants.Classroom.MinCapacity}."));

            if (capacity > Constants.Classroom.MaxCapacity)
                return Result.Failure<(string, int)>(Error.Create(
                    "Classroom.InvalidCapacity",
                    $"Classroom capacity cannot exceed {Constants.Classroom.MaxCapacity}."));

            return Result.Success((name, capacity));
        }
    }
}
