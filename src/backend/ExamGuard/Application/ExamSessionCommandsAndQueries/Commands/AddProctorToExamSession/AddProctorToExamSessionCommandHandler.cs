using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.ExamSessionCommandsAndQueries.Commands.AddProctorToExamSession
{
    public sealed class AddProctorToExamSessionCommandHandler : IRequestHandler<AddProctorToExamSessionCommand, Result>
    {
        private readonly IExamSessionRepository _examSessionRepository;
        private readonly IApplicationUserRepository _applicationUserRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<AddProctorToExamSessionCommandHandler> _logger;

        public AddProctorToExamSessionCommandHandler(
            IExamSessionRepository examSessionRepository,
            IApplicationUserRepository applicationUserRepository,
            IUnitOfWork unitOfWork,
            ILogger<AddProctorToExamSessionCommandHandler> logger)
        {
            _examSessionRepository = examSessionRepository;
            _applicationUserRepository = applicationUserRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<Result> Handle(AddProctorToExamSessionCommand request, CancellationToken cancellationToken)
        {
            var examSession = await _examSessionRepository.GetWithDetailsAsync(request.ExamSessionId, cancellationToken);
            if (examSession is null)
            {
                return Result.Failure(Error.Create(
                    "ExamSession.NotFound",
                    $"Exam session with ID '{request.ExamSessionId}' was not found."));
            }

            var users = await _applicationUserRepository.GetUsersWithExamSessionByIdsAsync(request.ProctorIds, cancellationToken);
            var foundUserIds = users.Select(u => u.Id).ToHashSet();
            var missingIds = request.ProctorIds.Where(id => !foundUserIds.Contains(id)).ToList();

            if (missingIds.Count > 0)
            {
                return Result.Failure(Error.Create(
                    "Proctor.NotFound",
                    $"Proctor(s) not found: {string.Join(", ", missingIds)}."));
            }

            var allProctorIdsQuery = await _applicationUserRepository.GetIdsOfAllProctorsAsync(cancellationToken);
            var validProctorIds = allProctorIdsQuery.Where(id => request.ProctorIds.Contains(id)).ToHashSet();
            var nonProctorIds = request.ProctorIds.Where(id => !validProctorIds.Contains(id)).ToList();

            if (nonProctorIds.Count > 0)
            {
                return Result.Failure(Error.Create(
                    "Proctor.InvalidRole",
                    $"User(s) do not have the Proctor role: {string.Join(", ", nonProctorIds)}."));
            }

            foreach (var proctor in users)
            {
                var addResult = examSession.AddProctor(proctor);
                if (addResult.IsFail)
                {
                    return addResult;
                }
            }

            if (await _unitOfWork.SaveChangesAsync(cancellationToken) == 0)
            {
                _logger.LogError("Failed to assign proctor(s) to exam session {ExamSessionId}.", request.ExamSessionId);
                return Result.Failure(Error.Create("Database.SaveFailed", "Failed to save changes."));
            }

            return Result.Success();
        }
    }
}
