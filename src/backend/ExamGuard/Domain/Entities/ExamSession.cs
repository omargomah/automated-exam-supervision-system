using Domain.Enums;
using Domain.Interfaces;
using Domain.Shared;
using Domain.ValueObjects;

namespace Domain.Entities
{
    public class ExamSession : Entity, IAggregateRoot
    {
        private readonly List<ExamSeatAssignment> _examSeatAssignments = new();
        private readonly List<AlertEvent> _alertEvents = new();
        private readonly List<ApplicationUser> _proctors = new();
        private ExamSession() : base(Guid.NewGuid()) { }

        private ExamSession(
            Guid id,
            string title,
            DateTime startTime,
            DateTime endTime,
            ExamSessionStatus status,
            Guid createdById,
            Guid classroomId,
            string classroomStaffEmail) : base(id)
        {
            Title = title;
            StartTime = startTime;
            EndTime = endTime;
            Status = status;
            CreatedById = createdById;
            ClassroomId = classroomId;
            ClassroomStaffEmail = classroomStaffEmail;
        }

        public string Title { get; private set; } = string.Empty;
        public DateTime StartTime { get; private set; }
        public DateTime EndTime { get; private set; }
        public ExamSessionStatus Status { get; private set; }
        public Guid CreatedById { get; private set; }
        public Guid ClassroomId { get; private set; }
        public string ClassroomStaffEmail { get; private set; } = string.Empty;

        public Classroom Classroom { get; private set; } = null!;
        public ApplicationUser CreatedBy { get; private set; } = null!;

        public IReadOnlyCollection<ExamSeatAssignment> ExamSeatAssignments => _examSeatAssignments.AsReadOnly();
        public IReadOnlyCollection<AlertEvent> AlertEvents => _alertEvents.AsReadOnly();
        public IReadOnlyCollection<ApplicationUser> Proctors => _proctors.AsReadOnly();
        public static Result<ExamSession> Create(
            string title,
            DateTime startTime,
            DateTime endTime,
            Guid createdById,
            Guid classroomId,
            string classroomStaffEmail,
            Guid? id = null)
        {
            var emailResult = Email.Create(classroomStaffEmail);
            if (emailResult.IsFail)
            {
                return Result.Failure<ExamSession>(emailResult.Error!);
            }

            title = title.Trim();

            return Result.Success(new ExamSession(
                id ?? Guid.NewGuid(),
                title,
                startTime,
                endTime,
                ExamSessionStatus.Scheduled,
                createdById,
                classroomId,
                emailResult.Value!.Value));
        }

        public Result Start()
        {
            if (Status == ExamSessionStatus.Completed)
            {
                return Result.Failure(Error.Create("ExamSession.AlreadyCompleted", "Cannot start an already completed exam session."));
            }

            Status = ExamSessionStatus.Active;
            return Result.Success();
        }

        public Result Pause()
        {
            if (Status != ExamSessionStatus.Active)
            {
                return Result.Failure(Error.Create("ExamSession.NotActive", "Only active exam sessions can be paused."));
            }

            Status = ExamSessionStatus.Paused;
            return Result.Success();
        }

        public Result Complete()
        {
            if (Status == ExamSessionStatus.Completed)
            {
                return Result.Failure(Error.Create("ExamSession.AlreadyCompleted", "Exam session is already completed."));
            }

            Status = ExamSessionStatus.Completed;
            return Result.Success();
        }

        public bool CompleteIfExpired(DateTime utcNow)
        {
            if (Status == ExamSessionStatus.Completed || EndTime > utcNow)
            {
                return false;
            }

            Status = ExamSessionStatus.Completed;
            return true;
        }

        public bool StartIfDue(DateTime utcNow)
        {
            if (Status != ExamSessionStatus.Scheduled || StartTime > utcNow || EndTime <= utcNow)
            {
                return false;
            }

            Status = ExamSessionStatus.Active;
            return true;
        }

        public Result Reschedule(DateTime startTime, DateTime endTime)
        {
            if (Status == ExamSessionStatus.Completed)
            {
                return Result.Failure(Error.Create("ExamSession.AlreadyCompleted", "Cannot reschedule a completed exam session."));
            }

            if (endTime <= startTime)
            {
                return Result.Failure(Error.Create("ExamSession.InvalidSchedule", "End time must be later than start time."));
            }

            StartTime = startTime;
            EndTime = endTime;

            return Result.Success();
        }

        public Result UpdateTitle(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return Result.Failure(Error.Create("ExamSession.TitleEmpty", "Exam session title cannot be empty."));
            }

            title = title.Trim();

            if (title.Length > Constants.ExamSession.TitleMaxLength)
            {
                return Result.Failure(Error.Create(
                    "ExamSession.TitleTooLong",
                    $"Exam session title cannot exceed {Constants.ExamSession.TitleMaxLength} characters."));
            }

            Title = title;
            return Result.Success();
        }

        public Result UpdateClassroomStaffEmail(string classroomStaffEmail)
        {
            var emailResult = Email.Create(classroomStaffEmail);
            if (emailResult.IsFail)
            {
                return Result.Failure(emailResult.Error!);
            }

            ClassroomStaffEmail = emailResult.Value!.Value;
            return Result.Success();
        }

        public Result AddProctor(ApplicationUser proctor)
        {
            if (proctor is null)
            {
                return Result.Failure(Error.Create("ExamSession.ProctorNull", "Proctor cannot be null."));
            }

            if (Status == ExamSessionStatus.Completed)
            {
                return Result.Failure(Error.Create("ExamSession.AlreadyCompleted", "Cannot assign proctors to a completed exam session."));
            }

            if (_proctors.Any(p => p.Id == proctor.Id) || proctor.ExamSessionId == Id)
            {
                return Result.Failure(Error.Create(
                    "ExamSession.ProctorAlreadyAssigned",
                    $"Proctor '{proctor.FullName}' ({proctor.Id}) is already assigned to this exam session."));
            }

            if (proctor.ExamSessionId.HasValue && proctor.ExamSessionId.Value != Id)
            {
                var otherSession = proctor.ExamSession;
                if (otherSession is not null)
                {
                    if (otherSession.Status != ExamSessionStatus.Completed &&
                        StartTime < otherSession.EndTime &&
                        EndTime > otherSession.StartTime)
                    {
                        return Result.Failure(Error.Create(
                            "ExamSession.ProctorScheduleConflict",
                            $"Proctor '{proctor.FullName}' ({proctor.Id}) is already assigned to another exam session ('{otherSession.Title}') at the same time."));
                    }

                    if (otherSession.Status != ExamSessionStatus.Completed)
                    {
                        return Result.Failure(Error.Create(
                            "ExamSession.ProctorAlreadyAssignedToAnotherSession",
                            $"Proctor '{proctor.FullName}' ({proctor.Id}) is already assigned to another active or scheduled exam session ('{otherSession.Title}')."));
                    }
                }
                else
                {
                    return Result.Failure(Error.Create(
                        "ExamSession.ProctorAlreadyAssignedToAnotherSession",
                        $"Proctor '{proctor.FullName}' ({proctor.Id}) is already assigned to another exam session."));
                }
            }

            _proctors.Add(proctor);
            return Result.Success();
        }
    }
}
