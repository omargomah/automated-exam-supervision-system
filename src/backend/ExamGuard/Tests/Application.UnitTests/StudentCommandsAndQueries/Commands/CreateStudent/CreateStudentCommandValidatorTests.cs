using Application.StudentCommandsAndQueries.Commands.CreateStudent;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentValidation.TestHelper;
using Microsoft.AspNetCore.Http;
using NSubstitute;

namespace Application.UnitTests.StudentCommandsAndQueries.Commands.CreateStudent;

public class CreateStudentCommandValidatorTests
{
    private readonly IStudentRepository _repo = Substitute.For<IStudentRepository>();

    private static IFormFile FileWithLength(long length)
    {
        var f = Substitute.For<IFormFile>();
        f.Length.Returns(length);
        return f;
    }

    [Fact]
    public async Task Validate_ValidUniqueStudent_HasNoErrors()
    {
        _repo.IsStudentCodeUniqueAsync("12345", Arg.Any<CancellationToken>()).Returns(true);
        var cmd = new CreateStudentCommand("Ali", "Hassan", "12345", FileWithLength(1024));
        (await new CreateStudentCommandValidator(_repo).TestValidateAsync(cmd)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_InvalidFields_ReportsErrors()
    {
        _repo.IsStudentCodeUniqueAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        var cmd = new CreateStudentCommand("", "", "ABC", FileWithLength(Constants.Student.MaxImageSizeInBytes));
        var result = await new CreateStudentCommandValidator(_repo).TestValidateAsync(cmd);
        result.ShouldHaveValidationErrorFor(x => x.FName);
        result.ShouldHaveValidationErrorFor(x => x.LName);
        result.ShouldHaveValidationErrorFor(x => x.StudentCode);
        result.ShouldHaveValidationErrorFor(x => x.Image);
    }
}
