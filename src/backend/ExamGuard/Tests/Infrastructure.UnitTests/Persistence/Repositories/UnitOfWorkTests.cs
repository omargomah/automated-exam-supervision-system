using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;
using Infrastructure.UnitTests.Common;

namespace Infrastructure.UnitTests.Persistence.Repositories;

public class UnitOfWorkTests
{
    [Fact]
    public async Task SaveChangesAsync_PersistsAddedEntities()
    {
        using var factory = new SqliteDbContextFactory();
        await using var context = factory.CreateContext();
        var uow = new UnitOfWork(context);
        var classroom = Classroom.Create("Hall A", 15).Value!;

        context.Classrooms.Add(classroom);
        var saved = await uow.SaveChangesAsync();

        saved.Should().Be(1);
        context.Classrooms.Should().ContainSingle(c => c.Id == classroom.Id);
    }
}
