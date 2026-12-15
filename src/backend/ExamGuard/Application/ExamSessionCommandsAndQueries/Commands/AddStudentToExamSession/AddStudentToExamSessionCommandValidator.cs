using Domain.Interfaces.IRepositories;
using FluentValidation;

namespace Application.ExamSessionCommandsAndQueries.Commands.AddStudentToExamSession
{
    public class AddStudentToExamSessionCommandValidator : AbstractValidator<AddStudentToExamSessionCommand>
    {
        public AddStudentToExamSessionCommandValidator(
            IExamSessionRepository examSessionRepository,
            IStudentRepository studentRepository,
            ISeatRepository seatRepository)
        {
            RuleFor(c => c.ExamSessionId)
                .NotEmpty()
                .WithMessage("Exam session ID is required.");

            RuleFor(c => c.StudentId)
                .NotEmpty()
                .WithMessage("Student ID is required.");

            RuleFor(c => c.SeatId)
                .NotEmpty()
                .WithMessage("Seat ID is required.");

            RuleFor(c => c)
                .CustomAsync(async (command, context, cancellationToken) =>
                {
                    if (command.ExamSessionId == Guid.Empty ||
                        command.StudentId == Guid.Empty ||
                        command.SeatId == Guid.Empty)
                    {
                        return;
                    }

                    var examSession = await examSessionRepository.GetWithDetailsAsync(command.ExamSessionId, cancellationToken);
                    if (examSession is null)
                    {
                        context.AddFailure(nameof(command.ExamSessionId), "Exam session does not exist.");
                        return;
                    }

                    if (examSession.ExamSeatAssignments.Count + 1 > examSession.Classroom.Capacity)
                    {
                        context.AddFailure(nameof(command.ExamSessionId),
                            $"Cannot add student: classroom capacity of {examSession.Classroom.Capacity} has been reached.");
                    }

                    var studentExists = await studentRepository.ExistsAsync(command.StudentId, cancellationToken);
                    if (!studentExists)
                    {
                        context.AddFailure(nameof(command.StudentId), "Student does not exist.");
                    }

                    if (examSession.ExamSeatAssignments.Any(esa => esa.StudentId == command.StudentId))
                    {
                        context.AddFailure(nameof(command.StudentId), "Student is already registered in this exam session.");
                    }

                    var seat = await seatRepository.GetAsync(command.SeatId, cancellationToken);
                    if (seat is null || seat.ClassroomId != examSession.ClassroomId)
                    {
                        context.AddFailure(nameof(command.SeatId), "Seat does not exist in the session's classroom.");
                    }

                    if (examSession.ExamSeatAssignments.Any(esa => esa.SeatId == command.SeatId))
                    {
                        context.AddFailure(nameof(command.SeatId), "Seat is already assigned to another student in this exam session.");
                    }
                });
        }
    }
}
