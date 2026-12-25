using Application.IServices;
using Application.StudentCommandsAndQueries.Commands.CreateStudent;
using Domain.Entities;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using Domain.ValueObjects;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Application.UnitTests.StudentCommandsAndQueries.Commands.CreateStudent;

public class CreateStudentCommandHandlerTests
{
    private readonly ICloudinaryService _cloudinary = Substitute.For<ICloudinaryService>();
    private readonly IStudentRepository _repo = Substitute.For<IStudentRepository>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();

    private CreateStudentCommandHandler CreateHandler() => new(
        _cloudinary, _repo, _uow, NullLogger<CreateStudentCommandHandler>.Instance);

    private static CreateStudentCommand ValidCommand(string fName = "Ali") =>
        new(fName, "Hassan", "12345", Substitute.For<IFormFile>());

    [Fact]
    public async Task Handle_WhenUploadFails_ReturnsErrorWithoutSaving()
    {
        _cloudinary.UploadImageAsync(Arg.Any<IFormFile>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<MediaFile>(Error.Create("Upload.Fail", "fail")));

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Upload.Fail");
        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenStudentCreationFails_DeletesUploadedImage()
    {
        var media = MediaFile.Create("https://cdn/s.jpg", "students/1").Value!;
        _cloudinary.UploadImageAsync(Arg.Any<IFormFile>(), Arg.Any<CancellationToken>()).Returns(Result.Success(media));

        var result = await CreateHandler().Handle(ValidCommand(fName: "   "), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Student.FirstNameEmpty");
        await _cloudinary.Received(1).DeleteImageAsync("students/1", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenSaveReturnsZero_DeletesUploadedImageAndReturnsFailure()
    {
        var media = MediaFile.Create("https://cdn/s.jpg", "students/1").Value!;
        _cloudinary.UploadImageAsync(Arg.Any<IFormFile>(), Arg.Any<CancellationToken>()).Returns(Result.Success(media));
        _uow.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(0);

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Student.SaveFailed");
        await _cloudinary.Received(1).DeleteImageAsync("students/1", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenSaveThrows_DeletesUploadedImageAndReturnsFailure()
    {
        var media = MediaFile.Create("https://cdn/s.jpg", "students/1").Value!;
        _cloudinary.UploadImageAsync(Arg.Any<IFormFile>(), Arg.Any<CancellationToken>()).Returns(Result.Success(media));
        _uow.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("db down"));

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Student.SaveFailed");
        await _cloudinary.Received(1).DeleteImageAsync("students/1", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenValid_SavesAndReturnsSuccess()
    {
        using var cts = new CancellationTokenSource();
        var media = MediaFile.Create("https://cdn/s.jpg", "students/1").Value!;
        _cloudinary.UploadImageAsync(Arg.Any<IFormFile>(), cts.Token).Returns(Result.Success(media));
        _uow.SaveChangesAsync(cts.Token).Returns(1);

        var result = await CreateHandler().Handle(ValidCommand(), cts.Token);

        result.IsSuccess.Should().BeTrue();
        await _repo.Received(1).AddAsync(Arg.Is<Student>(s => s.StudentCode == "12345"), cts.Token);
    }
}
