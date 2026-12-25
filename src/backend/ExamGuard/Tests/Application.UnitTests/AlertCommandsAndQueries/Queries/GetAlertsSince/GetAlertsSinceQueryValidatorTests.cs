using Application.AlertCommandsAndQueries.Queries.GetAlertsSince;
using FluentValidation.TestHelper;

namespace Application.UnitTests.AlertCommandsAndQueries.Queries.GetAlertsSince;

public class GetAlertsSinceQueryValidatorTests
{
    private readonly GetAlertsSinceQueryValidator _validator = new();

    [Fact]
    public void Validate_PastUtcTimestamp_HasNoErrors()
    {
        _validator.TestValidate(new GetAlertsSinceQuery(Guid.NewGuid(), DateTime.UtcNow.AddMinutes(-5)))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_EmptySessionOrFutureTimestamp_ReportsErrors()
    {
        var result = _validator.TestValidate(new GetAlertsSinceQuery(Guid.Empty, DateTime.UtcNow.AddMinutes(5)));
        result.ShouldHaveValidationErrorFor(x => x.ExamSessionId);
        result.ShouldHaveValidationErrorFor(x => x.Since);
    }
}
