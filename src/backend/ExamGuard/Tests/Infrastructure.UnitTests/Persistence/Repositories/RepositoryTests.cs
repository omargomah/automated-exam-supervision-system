using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;
using Infrastructure.UnitTests.Common;

namespace Infrastructure.UnitTests.Persistence.Repositories;

public class RepositoryTests
{
    [Fact]
    public async Task CrudOperations_PersistReadUpdateAndDelete()
    {
        using var factory = new SqliteDbContextFactory();
        await using var context = factory.CreateContext();
        var repo = new ClassroomRepository(context);
        var classroom = Classroom.Create("Hall A", 15).Value!;

        await repo.AddAsync(classroom);
        await context.SaveChangesAsync();

        (await repo.ExistsAsync(classroom.Id)).Should().BeTrue();
        (await repo.GetAsync(classroom.Id))!.Name.Should().Be("Hall A");
        (await repo.GetAllAsync()).Should().ContainSingle();

        classroom.Update("Hall B", 12);
        repo.Update(classroom);
        await context.SaveChangesAsync();
        (await repo.GetAsync(classroom.Id))!.Name.Should().Be("Hall B");

        repo.Delete(classroom);
        await context.SaveChangesAsync();
        (await repo.ExistsAsync(classroom.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task ExecutePaginationAsync_NormalizesInvalidPageAndPageSize()
    {
        using var factory = new SqliteDbContextFactory();
        await using var context = factory.CreateContext();
        var repo = new ClassroomRepository(context);
        for (int i = 1; i <= 3; i++)
        {
            await repo.AddAsync(Classroom.Create($"Hall {i}", 10).Value!);
        }
        await context.SaveChangesAsync();

        var page = await repo.ExecutePaginationAsync(repo.GetQuery().OrderBy(c => c.Name), page: 0, pageSize: -5);

        page.Page.Should().Be(1);
        page.PageSize.Should().Be(10);
        page.TotalCount.Should().Be(3);
        page.Items.Should().HaveCount(3);
    }
}
