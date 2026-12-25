using Domain.Entities;
using Domain.Shared;
using FluentAssertions;

namespace Domain.UnitTests.Entities;

public class ApplicationUserTests
{
    [Fact]
    public void Create_WithValidInputsAndNoId_ReturnsSuccessWithGeneratedId()
    {
        var result = ApplicationUser.Create("Omar", "Gomaa", "omar@examguard.local");

        result.IsSuccess.Should().BeTrue();
        var user = result.Value!;
        user.Id.Should().NotBe(Guid.Empty);
        user.FName.Should().Be("Omar");
        user.LName.Should().Be("Gomaa");
        user.Email.Value.Should().Be("omar@examguard.local");
        user.FullName.Should().Be("Omar Gomaa");
        user.ExamSessionId.Should().BeNull();
        user.CreatedExamSessions.Should().BeEmpty();
        user.ReviewedAlertEvents.Should().BeEmpty();
        user.AuditLogs.Should().BeEmpty();
    }

    [Fact]
    public void Create_WithExplicitId_UsesProvidedId()
    {
        var id = Guid.NewGuid();

        var result = ApplicationUser.Create("Omar", "Gomaa", "omar@examguard.local", id);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Id.Should().Be(id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-email")]
    public void Create_WithInvalidEmail_ReturnsFailure(string email)
    {
        var result = ApplicationUser.Create("Omar", "Gomaa", email);

        result.IsFail.Should().BeTrue();
        result.Error.Should().NotBeNull();
    }

    [Fact]
    public void Create_WithEmailWithSurroundingWhitespace_TrimsEmail()
    {
        var result = ApplicationUser.Create("Omar", "Gomaa", "  omar@examguard.local  ");

        result.IsSuccess.Should().BeTrue();
        result.Value!.Email.Value.Should().Be("omar@examguard.local");
    }

    [Fact]
    public void Create_WithNamesContainingWhitespace_TrimsNames()
    {
        var result = ApplicationUser.Create("  Omar  ", "  Gomaa  ", "omar@examguard.local");

        result.IsSuccess.Should().BeTrue();
        result.Value!.FName.Should().Be("Omar");
        result.Value.LName.Should().Be("Gomaa");
        result.Value.FullName.Should().Be("Omar Gomaa");
    }

    [Fact]
    public void Create_WithMaxLengthNames_ReturnsSuccess()
    {
        var maxFirst = new string('F', Constants.ApplicationUser.FirstNameMaxLength);
        var maxLast = new string('L', Constants.ApplicationUser.LastNameMaxLength);

        var result = ApplicationUser.Create(maxFirst, maxLast, "omar@examguard.local");

        result.IsSuccess.Should().BeTrue();
        result.Value!.FName.Should().Be(maxFirst);
        result.Value.LName.Should().Be(maxLast);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyOrWhitespaceFirstName_ReturnsFailure(string fName)
    {
        var result = ApplicationUser.Create(fName, "Gomaa", "omar@examguard.local");

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ApplicationUser.FirstNameEmpty");
    }

    [Fact]
    public void Create_WithFirstNameExceedingMaxLength_ReturnsFailure()
    {
        var tooLong = new string('F', Constants.ApplicationUser.FirstNameMaxLength + 1);

        var result = ApplicationUser.Create(tooLong, "Gomaa", "omar@examguard.local");

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ApplicationUser.FirstNameTooLong");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyOrWhitespaceLastName_ReturnsFailure(string lName)
    {
        var result = ApplicationUser.Create("Omar", lName, "omar@examguard.local");

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ApplicationUser.LastNameEmpty");
    }

    [Fact]
    public void Create_WithLastNameExceedingMaxLength_ReturnsFailure()
    {
        var tooLong = new string('L', Constants.ApplicationUser.LastNameMaxLength + 1);

        var result = ApplicationUser.Create("Omar", tooLong, "omar@examguard.local");

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ApplicationUser.LastNameTooLong");
    }

    [Fact]
    public void UpdateProfile_WithValidInputs_TrimsAndUpdatesNames()
    {
        var user = ApplicationUser.Create("OldFirst", "OldLast", "omar@examguard.local").Value!;

        var result = user.UpdateProfile("  NewFirst  ", "  NewLast  ");

        result.IsSuccess.Should().BeTrue();
        user.FName.Should().Be("NewFirst");
        user.LName.Should().Be("NewLast");
        user.FullName.Should().Be("NewFirst NewLast");
    }

    [Fact]
    public void UpdateProfile_WithMaxLengthNames_ReturnsSuccess()
    {
        var user = ApplicationUser.Create("A", "B", "omar@examguard.local").Value!;
        var maxFirst = new string('F', Constants.ApplicationUser.FirstNameMaxLength);
        var maxLast = new string('L', Constants.ApplicationUser.LastNameMaxLength);

        var result = user.UpdateProfile(maxFirst, maxLast);

        result.IsSuccess.Should().BeTrue();
        user.FName.Should().Be(maxFirst);
        user.LName.Should().Be(maxLast);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void UpdateProfile_WithEmptyOrWhitespaceFirstName_ReturnsFailureAndLeavesUnchanged(string fName)
    {
        var user = ApplicationUser.Create("Omar", "Gomaa", "omar@examguard.local").Value!;

        var result = user.UpdateProfile(fName, "Updated");

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ApplicationUser.FirstNameEmpty");
        user.FName.Should().Be("Omar");
        user.LName.Should().Be("Gomaa");
    }

    [Fact]
    public void UpdateProfile_WithFirstNameExceedingMaxLength_ReturnsFailureAndLeavesUnchanged()
    {
        var user = ApplicationUser.Create("Omar", "Gomaa", "omar@examguard.local").Value!;
        var tooLong = new string('F', Constants.ApplicationUser.FirstNameMaxLength + 1);

        var result = user.UpdateProfile(tooLong, "Updated");

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ApplicationUser.FirstNameTooLong");
        user.FName.Should().Be("Omar");
        user.LName.Should().Be("Gomaa");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void UpdateProfile_WithEmptyOrWhitespaceLastName_ReturnsFailureAndLeavesUnchanged(string lName)
    {
        var user = ApplicationUser.Create("Omar", "Gomaa", "omar@examguard.local").Value!;

        var result = user.UpdateProfile("Updated", lName);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ApplicationUser.LastNameEmpty");
        user.FName.Should().Be("Omar");
        user.LName.Should().Be("Gomaa");
    }

    [Fact]
    public void UpdateProfile_WithLastNameExceedingMaxLength_ReturnsFailureAndLeavesUnchanged()
    {
        var user = ApplicationUser.Create("Omar", "Gomaa", "omar@examguard.local").Value!;
        var tooLong = new string('L', Constants.ApplicationUser.LastNameMaxLength + 1);

        var result = user.UpdateProfile("Updated", tooLong);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ApplicationUser.LastNameTooLong");
        user.FName.Should().Be("Omar");
        user.LName.Should().Be("Gomaa");
    }
}
