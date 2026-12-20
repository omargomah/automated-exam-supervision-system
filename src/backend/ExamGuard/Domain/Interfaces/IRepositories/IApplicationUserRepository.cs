using Domain.Entities;

namespace Domain.Interfaces.IRepositories
{
    public interface IApplicationUserRepository : IRepository<ApplicationUser>
    {
        Task<ApplicationUser?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
        Task<IQueryable<Guid>> GetIdsOfAllProctorsAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ApplicationUser>> GetUsersWithExamSessionByIdsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);
    }
}
