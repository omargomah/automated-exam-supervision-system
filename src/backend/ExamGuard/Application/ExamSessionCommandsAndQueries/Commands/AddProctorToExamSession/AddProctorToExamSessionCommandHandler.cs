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
            var examSession = (await _examSessionRepository.GetWithDetailsAsync(request.ExamSessionId, cancellationToken))!;
            var proctor = (await _applicationUserRepository.GetUsersWithExamSessionByIdsAsync([request.ProctorId], cancellationToken)).First();

            var addResult = examSession.AddProctor(proctor);
            if (addResult.IsFail)
            {
                return addResult;
            }

            if (await _unitOfWork.SaveChangesAsync(cancellationToken) == 0)
            {
                _logger.LogError("Failed to assign proctor {ProctorId} to exam session {ExamSessionId}.", request.ProctorId, request.ExamSessionId);
                return Result.Failure(Error.Create("Database.SaveFailed", "Failed to save changes."));
            }

            return Result.Success();
        }
    }
}
