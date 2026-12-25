using Application.AlertCommandsAndQueries.Commands.ReviewAlert;
using Domain.Enums;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentValidation.TestHelper;
using NSubstitute;

namespace Application.UnitTests.AlertCommandsAndQueries.Commands.ReviewAlert;

public class ReviewAlertCommandValidatorTests
{
    private readonly IAlertEventRepository _repo = Substitute.For<IAlertEventRepository>();

    [Fact]
    public async Task Validate_ValidCommand_HasNoErrors()
    {
        var alertId = Guid.NewGuid();
        _repo.IsAlertExistAndPending(alertId, Arg.Any<CancellationToken>()).Returns(true);
        var result = await new ReviewAlertCommandValidator(_repo)
            .TestValidateAsync(new ReviewAlertCommand(alertId, Guid.NewGuid(), AlertStatus.Confirmed, "ok"));
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_InvalidCommand_ReportsErrors()
    {
        _repo.IsAlertExistAndPending(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(false);
        var result = await new ReviewAlertCommandValidator(_repo)
            .TestValidateAsync(new ReviewAlertCommand(Guid.NewGuid(), Guid.Empty, AlertStatus.Pending, new string('x', Constants.AlertEvent.ReviewerNoteMaxLength + 1)));
        result.ShouldHaveValidationErrorFor(x => x.AlertId);
        result.ShouldHaveValidationErrorFor(x => x.ReviewerId);
        result.ShouldHaveValidationErrorFor(x => x.Status);
        result.ShouldHaveValidationErrorFor(x => x.ReviewerNote);
    }
}
