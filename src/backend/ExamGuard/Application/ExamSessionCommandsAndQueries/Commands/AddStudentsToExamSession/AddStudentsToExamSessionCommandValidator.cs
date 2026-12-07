using Domain.Enums;
using Domain.Interfaces.IRepositories;
using FluentValidation;

namespace Application.ExamSessionCommandsAndQueries.Commands.AddStudentsToExamSession
{
    public class AddStudentsToExamSessionCommandValidator : AbstractValidator<AddStudentsToExamSessionCommand>
    {
        public AddStudentsToExamSessionCommandValidator(
            IExamSessionRepository examSessionRepository,
            IStudentRepository studentRepository,
            ISeatRepository seatRepository)
        {
            RuleFor(c => c.ExamSessionId)
                .NotEmpty()
                .WithMessage("Exam session ID is required.");

            RuleFor(c => c.Students)
                .NotEmpty()
                .WithMessage("At least one student must be provided.");

            RuleForEach(c => c.Students)
                .NotNull()
                .WithMessage("Student entry cannot be null.")
                .ChildRules(student =>
                {
                    student.RuleFor(s => s.StudentId)
                        .NotEmpty()
                        .WithMessage("Student ID is required.");

                    student.RuleFor(s => s.SeatId)
                        .Must(seatId => !seatId.HasValue || seatId.Value != Guid.Empty)
                        .WithMessage("Seat ID cannot be empty when provided.");
                });

            RuleFor(c => c.Students)
                .Custom((students, context) =>
                {
                    if (students is null || students.Count == 0)
                        return;

                    var validEntries = students.Where(s => s is not null).ToList();

                    var duplicateStudentIds = validEntries
                        .Where(s => s.StudentId != Guid.Empty)
                        .GroupBy(s => s.StudentId)
                        .Where(g => g.Count() > 1)
                        .Select(g => g.Key)
                        .ToList();

                    if (duplicateStudentIds.Count != 0)
                    {
                        context.AddFailure(
                            nameof(AddStudentsToExamSessionCommand.Students),
                            $"Duplicate student ID(s) found in the request: {string.Join(", ", duplicateStudentIds)}.");
                    }

                    var duplicateSeatIds = validEntries
                        .Where(s => s.SeatId.HasValue && s.SeatId.Value != Guid.Empty)
                        .GroupBy(s => s.SeatId!.Value)
                        .Where(g => g.Count() > 1)
                        .Select(g => g.Key)
                        .ToList();

                    if (duplicateSeatIds.Count != 0)
                    {
                        context.AddFailure(
                            nameof(AddStudentsToExamSessionCommand.Students),
                            $"Duplicate seat ID(s) found in the request: {string.Join(", ", duplicateSeatIds)}.");
                    }
                });

            RuleFor(c => c)
                .CustomAsync(async (command, context, cancellationToken) =>
                {
                    if (command.ExamSessionId == Guid.Empty || command.Students is null || command.Students.Count == 0)
                        return;

                    var examSession = await examSessionRepository.GetWithDetailsAsync(
                        command.ExamSessionId,
                        cancellationToken);

                    if (examSession is null)
                    {
                        context.AddFailure(nameof(command.ExamSessionId), "Exam session does not exist.");
                        return;
                    }

                    if (examSession.Status == ExamSessionStatus.Completed)
                    {
                        context.AddFailure(
                            nameof(command.ExamSessionId),
                            "Cannot add students to a completed exam session.");
                    }

                    var validEntries = command.Students.Where(s => s is not null).ToList();
                    var requestedStudentIds = validEntries
                        .Where(s => s.StudentId != Guid.Empty)
                        .Select(s => s.StudentId)
                        .Distinct()
                        .ToList();

                    int existingCount = examSession.ExamSeatAssignments.Count;
                    if (existingCount + requestedStudentIds.Count > examSession.Classroom.Capacity)
                    {
                        context.AddFailure(
                            nameof(command.Students),
                            $"Adding {requestedStudentIds.Count} student(s) exceeds classroom capacity of {examSession.Classroom.Capacity}. " +
                            $"Current students: {existingCount}, available slots: {Math.Max(0, examSession.Classroom.Capacity - existingCount)}.");
                    }

                    if (requestedStudentIds.Count != 0)
                    {
                        var existingStudentIds = (await studentRepository.GetExistingIdsAsync(
                            requestedStudentIds,
                            cancellationToken)).ToHashSet();

                        var missingStudentIds = requestedStudentIds
                            .Where(id => !existingStudentIds.Contains(id))
                            .ToList();

                        if (missingStudentIds.Count != 0)
                        {
                            context.AddFailure(
                                nameof(command.Students),
                                $"Student(s) do not exist: {string.Join(", ", missingStudentIds)}.");
                        }

                        var assignedStudentIds = examSession.ExamSeatAssignments
                            .Select(esa => esa.StudentId)
                            .ToHashSet();

                        var alreadyAssignedStudentIds = requestedStudentIds
                            .Where(id => assignedStudentIds.Contains(id))
                            .ToList();

                        if (alreadyAssignedStudentIds.Count != 0)
                        {
                            context.AddFailure(
                                nameof(command.Students),
                                $"Student(s) already registered in this exam session: {string.Join(", ", alreadyAssignedStudentIds)}.");
                        }
                    }

                    var requestedSeatIds = validEntries
                        .Where(s => s.SeatId.HasValue && s.SeatId.Value != Guid.Empty)
                        .Select(s => s.SeatId!.Value)
                        .Distinct()
                        .ToList();

                    if (requestedSeatIds.Count != 0)
                    {
                        var seats = await seatRepository.GetSeatsByClassroomIdAsync(examSession.ClassroomId, cancellationToken);
                        var seatsById = seats.ToDictionary(s => s.Id);

                        var missingSeatIds = requestedSeatIds
                            .Where(id => !seatsById.ContainsKey(id))
                            .ToList();

                        if (missingSeatIds.Count != 0)
                        {
                            context.AddFailure(
                                nameof(command.Students),
                                $"Seat(s) do not exist in the exam session's classroom: {string.Join(", ", missingSeatIds)}.");
                        }

                        var occupiedSeatIds = examSession.ExamSeatAssignments
                            .Where(esa => esa.SeatId.HasValue)
                            .Select(esa => esa.SeatId!.Value)
                            .ToHashSet();

                        var conflictingSeatIds = requestedSeatIds
                            .Where(id => occupiedSeatIds.Contains(id))
                            .ToList();

                        if (conflictingSeatIds.Count != 0)
                        {
                            context.AddFailure(
                                nameof(command.Students),
                                $"Seat(s) already assigned in this exam session: {string.Join(", ", conflictingSeatIds)}.");
                        }
                    }
                });
        }
    }
}
