using Application.Behaviors;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using NSubstitute;

namespace Application.UnitTests.Behaviors;

public class ValidationBehaviorsTests
{
    public sealed record TestRequest(string Name) : IRequest<string>;

    [Fact]
    public async Task Handle_WhenNoValidators_CallsNextDirectly()
    {
        var behavior = new ValidationBehaviors<TestRequest, string>([]);
        var nextCalled = false;

        var response = await behavior.Handle(
            new TestRequest("ok"),
            _ => { nextCalled = true; return Task.FromResult("done"); },
            CancellationToken.None);

        nextCalled.Should().BeTrue();
        response.Should().Be("done");
    }

    [Fact]
    public async Task Handle_WhenAllValidatorsPass_CallsNextAndForwardsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        var validator = Substitute.For<IValidator<TestRequest>>();
        validator.ValidateAsync(Arg.Any<ValidationContext<TestRequest>>(), cts.Token)
            .Returns(new ValidationResult());

        var behavior = new ValidationBehaviors<TestRequest, string>([validator]);
        var nextCalled = false;

        var response = await behavior.Handle(
            new TestRequest("ok"),
            ct => { nextCalled = true; ct.Should().Be(cts.Token); return Task.FromResult("ok"); },
            cts.Token);

        nextCalled.Should().BeTrue();
        response.Should().Be("ok");
        await validator.Received(1).ValidateAsync(Arg.Any<ValidationContext<TestRequest>>(), cts.Token);
    }

    [Fact]
    public async Task Handle_WhenMultipleValidatorsFail_ThrowsValidationExceptionWithoutCallingNext()
    {
        var v1 = Substitute.For<IValidator<TestRequest>>();
        v1.ValidateAsync(Arg.Any<ValidationContext<TestRequest>>(), Arg.Any<CancellationToken>())
            .Returns(new ValidationResult([new ValidationFailure("Name", "Required")]));

        var v2 = Substitute.For<IValidator<TestRequest>>();
        v2.ValidateAsync(Arg.Any<ValidationContext<TestRequest>>(), Arg.Any<CancellationToken>())
            .Returns(new ValidationResult([new ValidationFailure("Name", "Too short")]));

        var behavior = new ValidationBehaviors<TestRequest, string>([v1, v2]);
        var nextCalled = false;

        var act = () => behavior.Handle(
            new TestRequest(""),
            _ => { nextCalled = true; return Task.FromResult("should not run"); },
            CancellationToken.None);

        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().HaveCount(2);
        nextCalled.Should().BeFalse();
    }
}
