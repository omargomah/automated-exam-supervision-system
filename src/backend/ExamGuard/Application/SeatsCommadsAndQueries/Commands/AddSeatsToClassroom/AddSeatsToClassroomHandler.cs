using Domain.Entities;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.SeatsCommadsAndQueries.Commands.AddSeatsToClassroom
{
    public class AddSeatsToClassroomHandler : IRequestHandler<AddSeatsToClassroomCommand, Result<List<Guid>>>
    {
        private readonly ISeatRepository _seatRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<AddSeatsToClassroomHandler> _logger;

        public AddSeatsToClassroomHandler(
            ISeatRepository seatRepository,
            IUnitOfWork unitOfWork,
            ILogger<AddSeatsToClassroomHandler> logger)
        {
            _seatRepository = seatRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<Result<List<Guid>>> Handle(AddSeatsToClassroomCommand command, CancellationToken cancellationToken)
        {
            var createdSeatIds = new List<Guid>();

            foreach (var seatDto in command.Seats)
            {
                var seatResult = Seat.Create(command.ClassroomId, seatDto.X_Coordinate, seatDto.Y_Coordinate, seatDto.Label);
                if (seatResult.IsFail)
                {
                    return Result.Failure<List<Guid>>(seatResult.Error!);
                }

                var newSeat = seatResult.Value!;
                await _seatRepository.AddAsync(newSeat, cancellationToken);
                createdSeatIds.Add(newSeat.Id);
            }
            try
            {
                if(await _unitOfWork.SaveChangesAsync(cancellationToken) == 0)
                {
                    _logger.LogWarning("No changes saved to the database.");
                    return Result.Failure<List<Guid>>(Error.Create("Database.SaveFailed", "No changes were saved to the database."));
                }
            }
            catch (Exception)
            {
                _logger.LogError("An error occurred while saving changes to the database.");
                throw;
            }

            return Result.Success(createdSeatIds);
        }
    }
}
