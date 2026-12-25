using System.Text.Json;
using API.ExceptionsHandlers;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Api.UnitTests.ExceptionsHandlers;

public class GlobalExceptionHandlerTests
{
    [Fact]
    public async Task TryHandleAsync_WhenValidationException_Returns400ValidationProblemDetails()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var ex = new ValidationException([
            new ValidationFailure("Email", "Required"),
            new ValidationFailure("Email", "Invalid"),
            new ValidationFailure("Password", "Too short")
        ]);

        var handled = await new GlobalExceptionHandler().TryHandleAsync(context, ex, CancellationToken.None);

        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        context.Response.Body.Position = 0;
        var body = await JsonSerializer.DeserializeAsync<ValidationProblemDetails>(context.Response.Body, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        body!.Title.Should().Be("Invalid Input");
        body.Errors["Email"].Should().BeEquivalentTo(["Required", "Invalid"]);
        body.Errors["Password"].Should().BeEquivalentTo(["Too short"]);
    }

    [Fact]
    public async Task TryHandleAsync_WhenGeneralException_Returns500ProblemDetails()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var ex = new InvalidOperationException("Something broke");

        var handled = await new GlobalExceptionHandler().TryHandleAsync(context, ex, CancellationToken.None);

        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        context.Response.Body.Position = 0;
        var body = await JsonSerializer.DeserializeAsync<ProblemDetails>(context.Response.Body, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        body!.Title.Should().Be("Internal Server Error");
        body.Detail.Should().Be("Something broke");
    }
}
