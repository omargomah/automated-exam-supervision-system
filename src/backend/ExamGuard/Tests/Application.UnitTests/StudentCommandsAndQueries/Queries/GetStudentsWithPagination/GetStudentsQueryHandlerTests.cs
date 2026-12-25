using Application.StudentCommandsAndQueries.Queries.GetStudentsWithPagination;
using Application.UnitTests.Common;
using Domain.Entities;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentAssertions;

namespace Application.UnitTests.StudentCommandsAndQueries.Queries.GetStudentsWithPagination;

[Collection(MapsterCollection.Name)]
public class GetStudentsQueryHandlerTests
{
    public GetStudentsQueryHandlerTests(MapsterTestFixture _) { }

    [Fact]
    public async Task Handle_AppliesSearchStudentCodeAndOrdering()
    {
        var s1 = Student.Create("Zara", "Ali", "2001", "https://cdn/1.jpg", "id1").Value!;
        var s2 = Student.Create("Ali", "Omar", "1001", "https://cdn/2.jpg", "id2").Value!;
        var s3 = Student.Create("Ali", "Badr", "1002", "https://cdn/3.jpg", "id3").Value!;
        var repo = new FakeStudentRepository([s1, s2, s3]);
        var handler = new GetStudentsQueryHandler(repo);

        var all = await handler.Handle(new GetStudentsQuery(PageNumber: 1, PageSize: 10), CancellationToken.None);
        all.Items.Select(i => i.StudentCode).Should().Equal("1002", "1001", "2001");

        var byCode = await handler.Handle(new GetStudentsQuery(StudentCode: "  1001  "), CancellationToken.None);
        byCode.Items.Should().ContainSingle(i => i.StudentCode == "1001");

        var bySearch = await handler.Handle(new GetStudentsQuery(Search: "  Zara  "), CancellationToken.None);
        bySearch.Items.Should().ContainSingle(i => i.StudentCode == "2001");
    }

    private sealed class FakeStudentRepository(List<Student> students) : IStudentRepository
    {
        public IQueryable<Student> GetQuery() => students.AsQueryable();
        public Task<PaginateList<T>> ExecutePaginationAsync<T>(IQueryable<T> query, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
        {
            var items = query.ToList();
            return Task.FromResult(PaginateList<T>.CreateAsync(items, items.Count, page, pageSize));
        }
        public ValueTask AddAsync(Student entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Student?> GetAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Student>> GetAllAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public void Update(Student entity) => throw new NotImplementedException();
        public void Delete(Student entity) => throw new NotImplementedException();
        public Task<Student?> GetByStudentCodeAsync(string studentCode, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> IsStudentCodeUniqueAsync(string studentCode, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Student>> SearchByNameAsync(string searchTerm, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Student>> GetStudentsByExamSessionAsync(Guid examSessionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
