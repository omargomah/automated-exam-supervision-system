using Application.AlertCommandsAndQueries.Queries.GetAlertDetails;
using Domain.Interfaces.IRepositories;
using FluentValidation.TestHelper;
using NSubstitute;

namespace Application.UnitTests.AlertCommandsAndQueries.Queries.GetAlertDetails;

public class GetAlertDetailsQueryValidatorTests
{
    private readonly IAlertEventRepository _repo = Substitute.For<IAlertEventRepository>();

    [Fact]
    public async Task Validate_ExistingAlert_HasNoErrors()
    {
        var id = Guid.NewGuid();
        _repo.ExistsAsync(id, Arg.Any<CancellationToken>()).Returns(true);
        var result = await new GetAlertDetailsQueryValidator(_repo).TestValidateAsync(new GetAlertDetailsQuery(id));
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_EmptyOrMissingAlert_ReportsError()
    {
        _repo.ExistsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(false);
        var validator = new GetAlertDetailsQueryValidator(_repo);
        (await validator.TestValidateAsync(new GetAlertDetailsQuery(Guid.Empty))).ShouldHaveValidationErrorFor(x => x.AlertId);
        (await validator.TestValidateAsync(new GetAlertDetailsQuery(Guid.NewGuid()))).ShouldHaveValidationErrorFor(x => x.AlertId);
    }
}
