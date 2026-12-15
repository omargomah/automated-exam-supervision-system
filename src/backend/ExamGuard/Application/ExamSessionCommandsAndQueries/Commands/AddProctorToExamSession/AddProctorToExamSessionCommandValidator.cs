using Domain.Enums;
using Domain.Interfaces.IRepositories;
using FluentValidation;

namespace Application.ExamSessionCommandsAndQueries.Commands.AddProctorToExamSession
{
    public sealed class AddProctorToExamSessionCommandValidator : AbstractValidator<AddProctorToExamSessionCommand>
    {
        public AddProctorToExamSessionCommandValidator(
            IExamSessionRepository examSessionRepository,
            IApplicationUserRepository applicationUserRepository)
        {
            RuleFor(x => x.ExamSessionId)
                .NotEmpty()
                .WithMessage("Exam session ID is required.");

            RuleFor(x => x.ProctorId)
                .NotEmpty()
                .WithMessage("Proctor ID is required.");

            RuleFor(x => x)
                .CustomAsync(async (command, context, cancellationToken) =>
                {
                    if (command.ExamSessionId == Guid.Empty || command.ProctorId == Guid.Empty)
                        return;

                    var examSession = await examSessionRepository.GetWithDetailsAsync(command.ExamSessionId, cancellationToken);
                    if (examSession is null)
                    {
                        context.AddFailure(nameof(command.ExamSessionId),
                            $"Exam session with ID '{command.ExamSessionId}' was not found.");
                        return;
                    }

                    if (examSession.Status == ExamSessionStatus.Completed)
                    {
                        context.AddFailure(nameof(command.ExamSessionId),
                            "Cannot assign proctors to a completed exam session.");
                    }

                    var users = await applicationUserRepository.GetUsersWithExamSessionByIdsAsync([command.ProctorId], cancellationToken);
                    var proctor = users.FirstOrDefault();

                    if (proctor is null)
                    {
                        context.AddFailure(nameof(command.ProctorId),
                            $"Proctor with ID '{command.ProctorId}' was not found.");
                        return;
                    }

                    var allProctorIdsQuery = await applicationUserRepository.GetIdsOfAllProctorsAsync(cancellationToken);
                    if (!allProctorIdsQuery.Contains(command.ProctorId))
                    {
                        context.AddFailure(nameof(command.ProctorId),
                            $"User with ID '{command.ProctorId}' does not have the Proctor role.");
                    }

                    if (examSession.Proctors.Any(p => p.Id == proctor.Id) || proctor.ExamSessionId == examSession.Id)
                    {
                        context.AddFailure(nameof(command.ProctorId),
                            $"Proctor '{proctor.FullName}' ({proctor.Id}) is already assigned to this exam session.");
                    }
                    else if (proctor.ExamSessionId.HasValue && proctor.ExamSessionId.Value != examSession.Id)
                    {
                        var otherSession = proctor.ExamSession;
                        if (otherSession is not null)
                        {
                            if (otherSession.Status != ExamSessionStatus.Completed &&
                                examSession.StartTime < otherSession.EndTime &&
                                examSession.EndTime > otherSession.StartTime)
                            {
                                context.AddFailure(nameof(command.ProctorId),
                                    $"Proctor '{proctor.FullName}' ({proctor.Id}) is already assigned to another exam session ('{otherSession.Title}') at the same time.");
                            }
                            else if (otherSession.Status != ExamSessionStatus.Completed)
                            {
                                context.AddFailure(nameof(command.ProctorId),
                                    $"Proctor '{proctor.FullName}' ({proctor.Id}) is already assigned to another active or scheduled exam session ('{otherSession.Title}').");
                            }
                        }
                        else
                        {
                            context.AddFailure(nameof(command.ProctorId),
                                $"Proctor '{proctor.FullName}' ({proctor.Id}) is already assigned to another exam session.");
                        }
                    }
                });
        }
    }
}
