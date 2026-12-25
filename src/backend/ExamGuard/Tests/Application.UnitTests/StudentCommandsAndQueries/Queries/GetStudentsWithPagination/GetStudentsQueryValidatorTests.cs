using Application.StudentCommandsAndQueries.Queries.GetStudentsWithPagination;
using FluentValidation.TestHelper;

namespace Application.UnitTests.StudentCommandsAndQueries.Queries.GetStudentsWithPagination;

public class GetStudentsQueryValidatorTests
{
    private readonly GetStudentsQueryValidator _validator = new();

    [Fact]
    public void Validate_ValidPaging_HasNoErrors()
    {
        _validator.TestValidate(new GetStudentsQuery(PageNumber: 1, PageSize: 10)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_NonPositivePaging_ReportsErrors()
    {
        var result = _validator.TestValidate(new GetStudentsQuery(PageNumber: 0, PageSize: 0));
        result.ShouldHaveValidationErrorFor(x => x.PageNumber);
        result.ShouldHaveValidationErrorFor(x => x.PageSize);
    }
}
