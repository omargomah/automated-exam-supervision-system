using Application.ProctorCommandsAndQueries.Queries.GetAllProctors;
using Application.UnitTests.Common;
using Domain.Entities;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentAssertions;

namespace Application.UnitTests.ProctorCommandsAndQueries.Queries.GetAllProctors;

[Collection(MapsterCollection.Name)]
public class GetAllProctorQueryHandlerTests
{
    public GetAllProctorQueryHandlerTests(MapsterTestFixture _) { }

    [Fact]
    public async Task Handle_FiltersToProctorIdsAndOptionalName()
    {
        var p1 = ApplicationUser.Create("Ali", "Nour", "ali@examguard.local").Value!;
        var p2 = ApplicationUser.Create("Mona", "Said", "mona@examguard.local").Value!;
        var admin = ApplicationUser.Create("Admin", "User", "admin@examguard.local").Value!;
        var repo = new FakeUserRepository([p1, p2, admin], [p1.Id, p2.Id]);
        var handler = new GetAllProctorQueryHandler(repo);

        var all = await handler.Handle(new GetAllProctorQuery(1, 10, null), CancellationToken.None);
        all.Items.Select(i => i.Id).Should().BeEquivalentTo([p1.Id, p2.Id]);

        var filtered = await handler.Handle(new GetAllProctorQuery(1, 10, Name: "  Mona  "), CancellationToken.None);
        filtered.Items.Should().ContainSingle(i => i.Id == p2.Id && i.Name == "Mona Said");
    }

    private sealed class FakeUserRepository(List<ApplicationUser> users, List<Guid> proctorIds) : IApplicationUserRepository
    {
        public Task<IQueryable<Guid>> GetIdsOfAllProctorsAsync(CancellationToken cancellationToken = default) => Task.FromResult(proctorIds.AsQueryable());
        public IQueryable<ApplicationUser> GetQuery() => users.AsQueryable();
        public Task<PaginateList<T>> ExecutePaginationAsync<T>(IQueryable<T> query, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
        {
            var items = query.ToList();
            return Task.FromResult(PaginateList<T>.CreateAsync(items, items.Count, page, pageSize));
        }
        public ValueTask AddAsync(ApplicationUser entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<ApplicationUser?> GetAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<ApplicationUser>> GetAllAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public void Update(ApplicationUser entity) => throw new NotImplementedException();
        public void Delete(ApplicationUser entity) => throw new NotImplementedException();
        public Task<ApplicationUser?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<ApplicationUser>> GetUsersWithExamSessionByIdsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
