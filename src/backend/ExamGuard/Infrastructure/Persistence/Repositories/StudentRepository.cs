using Domain.Entities;
using Domain.Interfaces.IRepositories;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories
{
    public class StudentRepository : Repository<Student>, IStudentRepository
    {
        public StudentRepository(ApplicationDbContext dbContext) : base(dbContext)
        {
        }

        public async Task<IReadOnlyList<Student>> SearchByNameAsync(string name, CancellationToken cancellationToken = default) =>
            await _set.Where(s => s.FName.Contains(name) || s.LName.Contains(name))
                      .ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<Student>> GetStudentsByExamSessionAsync(Guid examSessionId, CancellationToken cancellationToken = default) =>
            await _set.Where(s => s.ExamSeatAssignments.Any(esa => esa.ExamSessionId == examSessionId))
                      .ToListAsync(cancellationToken);

        public async Task<bool> IsStudentCodeUniqueAsync(string studentCode, CancellationToken cancellationToken = default) =>
            !await _set.AnyAsync(s => s.StudentCode == studentCode.Trim(), cancellationToken);

        public async Task<IReadOnlyList<Guid>> GetExistingIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
        {
            var idList = ids.Distinct().ToList();
            if (idList.Count == 0)
                return Array.Empty<Guid>();

            return await _set
                .Where(s => idList.Contains(s.Id))
                .Select(s => s.Id)
                .ToListAsync(cancellationToken);
        }
    }
}
