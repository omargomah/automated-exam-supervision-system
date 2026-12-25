using Domain.Entities;
using Domain.Shared;
using FluentAssertions;

namespace Domain.UnitTests.Entities;

public class AuditLogTests
{
    [Fact]
    public void Create_WithValidInputs_TrimsAndSetsProperties()
    {
        var id = Guid.NewGuid();
        var entityId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var before = DateTime.UtcNow;

        var result = AuditLog.Create("  ExamSession.Created  ", "  ExamSession  ", entityId, "  Created session  ", userId, id);

        var after = DateTime.UtcNow;
        result.IsSuccess.Should().BeTrue();
        var log = result.Value!;
        log.Id.Should().Be(id);
        log.Action.Should().Be("ExamSession.Created");
        log.EntityName.Should().Be("ExamSession");
        log.EntityId.Should().Be(entityId);
        log.Details.Should().Be("Created session");
        log.ApplicationUserId.Should().Be(userId);
        log.CreatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankDetails_SetsDetailsToNull(string? details)
    {
        var result = AuditLog.Create("Action", "Entity", details: details);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Details.Should().BeNull();
    }

    [Fact]
    public void Create_AtMaxLengths_ReturnsSuccess()
    {
        var result = AuditLog.Create(
            new string('a', Constants.AuditLog.ActionMaxLength),
            new string('e', Constants.AuditLog.EntityNameMaxLength),
            details: new string('d', Constants.AuditLog.DetailsMaxLength));

        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyAction_ReturnsFailure(string action)
    {
        var result = AuditLog.Create(action, "Entity");

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("AuditLog.ActionEmpty");
    }

    [Fact]
    public void Create_WithActionTooLong_ReturnsFailure()
    {
        var result = AuditLog.Create(new string('a', Constants.AuditLog.ActionMaxLength + 1), "Entity");

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("AuditLog.ActionTooLong");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyEntityName_ReturnsFailure(string entityName)
    {
        var result = AuditLog.Create("Action", entityName);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("AuditLog.EntityNameEmpty");
    }

    [Fact]
    public void Create_WithEntityNameTooLong_ReturnsFailure()
    {
        var result = AuditLog.Create("Action", new string('e', Constants.AuditLog.EntityNameMaxLength + 1));

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("AuditLog.EntityNameTooLong");
    }

    [Fact]
    public void Create_WithDetailsTooLong_ReturnsFailure()
    {
        var result = AuditLog.Create("Action", "Entity", details: new string('d', Constants.AuditLog.DetailsMaxLength + 1));

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("AuditLog.DetailsTooLong");
    }
}
