using Domain.Entities;
using Domain.Shared;
using Domain.ValueObjects;
using FluentAssertions;

namespace Domain.UnitTests.Entities;

public class StudentTests
{
    private static MediaFile CreateMedia() => MediaFile.Create("https://cdn.example.com/s.jpg", "students/1").Value!;

    [Fact]
    public void Create_WithValidMediaOverload_TrimsAndSetsProperties()
    {
        var id = Guid.NewGuid();
        var media = CreateMedia();

        var result = Student.Create("  Ali  ", "  Hassan  ", "  12345  ", media, id);

        result.IsSuccess.Should().BeTrue();
        var student = result.Value!;
        student.Id.Should().Be(id);
        student.FName.Should().Be("Ali");
        student.LName.Should().Be("Hassan");
        student.StudentCode.Should().Be("12345");
        student.FullName.Should().Be("Ali Hassan");
        student.ImageUrl.Should().Be(media);
    }

    [Fact]
    public void Create_WithValidUrlOverload_CreatesMediaAndStudent()
    {
        var result = Student.Create("Ali", "Hassan", "12345", "https://cdn.example.com/s.jpg", "students/1");

        result.IsSuccess.Should().BeTrue();
        result.Value!.ImageUrl.Url.Should().Be("https://cdn.example.com/s.jpg");
        result.Value.ImageUrl.PublicId.Should().Be("students/1");
    }

    [Fact]
    public void Create_WithInvalidMediaStrings_ReturnsFailure()
    {
        var result = Student.Create("Ali", "Hassan", "12345", "", "students/1");

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("MediaFile.UrlEmpty");
    }

    [Fact]
    public void Create_WithNullMedia_ReturnsFailure()
    {
        var result = Student.Create("Ali", "Hassan", "12345", null!);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Student.ImageUrlNull");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyFirstName_ReturnsFailure(string fName)
    {
        var result = Student.Create(fName, "Hassan", "12345", CreateMedia());

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Student.FirstNameEmpty");
    }

    [Fact]
    public void Create_WithFirstNameTooLong_ReturnsFailure()
    {
        var result = Student.Create(new string('A', Constants.Student.FirstNameMaxLength + 1), "Hassan", "12345", CreateMedia());

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Student.FirstNameTooLong");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyLastName_ReturnsFailure(string lName)
    {
        var result = Student.Create("Ali", lName, "12345", CreateMedia());

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Student.LastNameEmpty");
    }

    [Fact]
    public void Create_WithLastNameTooLong_ReturnsFailure()
    {
        var result = Student.Create("Ali", new string('H', Constants.Student.LastNameMaxLength + 1), "12345", CreateMedia());

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Student.LastNameTooLong");
    }

    [Theory]
    [InlineData("", "Student.StudentCodeEmpty")]
    [InlineData("   ", "Student.StudentCodeEmpty")]
    [InlineData("12A45", "Student.StudentCodeInvalidFormat")]
    [InlineData("12-45", "Student.StudentCodeInvalidFormat")]
    public void Create_WithInvalidStudentCode_ReturnsFailure(string code, string expectedError)
    {
        var result = Student.Create("Ali", "Hassan", code, CreateMedia());

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be(expectedError);
    }

    [Fact]
    public void Create_WithStudentCodeTooLong_ReturnsFailure()
    {
        var result = Student.Create("Ali", "Hassan", new string('1', Constants.Student.StudentCodeMaxLength + 1), CreateMedia());

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Student.StudentCodeTooLong");
    }

    [Fact]
    public void UpdateProfile_WithValidUrlOverload_TrimsAndUpdates()
    {
        var student = Student.Create("Ali", "Hassan", "12345", CreateMedia()).Value!;

        var result = student.UpdateProfile("  Omar  ", "  Nabil  ", "https://cdn.example.com/new.jpg", "students/2");

        result.IsSuccess.Should().BeTrue();
        student.FName.Should().Be("Omar");
        student.LName.Should().Be("Nabil");
        student.ImageUrl.PublicId.Should().Be("students/2");
    }

    [Fact]
    public void UpdateProfile_WithNullMedia_ReturnsFailureAndLeavesUnchanged()
    {
        var media = CreateMedia();
        var student = Student.Create("Ali", "Hassan", "12345", media).Value!;

        var result = student.UpdateProfile("Omar", "Nabil", null!);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Student.ImageUrlNull");
        student.FName.Should().Be("Ali");
        student.ImageUrl.Should().Be(media);
    }

    [Fact]
    public void UpdateStudentCode_WithValidDigits_TrimsAndUpdates()
    {
        var student = Student.Create("Ali", "Hassan", "12345", CreateMedia()).Value!;

        var result = student.UpdateStudentCode("  98765  ");

        result.IsSuccess.Should().BeTrue();
        student.StudentCode.Should().Be("98765");
    }

    [Fact]
    public void UpdateStudentCode_WithNonDigits_ReturnsFailureAndLeavesUnchanged()
    {
        var student = Student.Create("Ali", "Hassan", "12345", CreateMedia()).Value!;

        var result = student.UpdateStudentCode("ABC");

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Student.StudentCodeInvalidFormat");
        student.StudentCode.Should().Be("12345");
    }
}
