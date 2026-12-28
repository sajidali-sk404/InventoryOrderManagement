using System.Text.Json;
using FluentAssertions;
using InventoryOrderManagement.Api.Middleware;
using InventoryOrderManagement.Core.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace InventoryOrderManagement.Tests.Middleware;

public class ExceptionHandlingMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_NotFoundException_Returns404ProblemDetails()
    {
        // Arrange
        var context = CreateHttpContext();
        var middleware = CreateMiddleware(_ => throw new NotFoundException("Product", 42));

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        var body = await ReadProblemDetailsAsync(context);
        body.GetProperty("status").GetInt32().Should().Be(404);
        body.GetProperty("detail").GetString().Should().Contain("Product");
    }

    [Fact]
    public async Task InvokeAsync_ConflictException_Returns409ProblemDetails()
    {
        // Arrange
        var context = CreateHttpContext();
        var middleware = CreateMiddleware(_ => throw new ConflictException("SKU already exists."));

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        var body = await ReadProblemDetailsAsync(context);
        body.GetProperty("detail").GetString().Should().Be("SKU already exists.");
    }

    [Fact]
    public async Task InvokeAsync_DomainException_Returns400ProblemDetails()
    {
        // Arrange
        var context = CreateHttpContext();
        var middleware = CreateMiddleware(_ => throw new DomainException("Quantity must be positive."));

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        var body = await ReadProblemDetailsAsync(context);
        body.GetProperty("title").GetString().Should().Be("Business rule violation");
    }

    [Fact]
    public async Task InvokeAsync_UnhandledException_Returns500WithoutLeakingMessage()
    {
        // Arrange
        var context = CreateHttpContext();
        var middleware = CreateMiddleware(_ => throw new InvalidOperationException("Database password leaked"));

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        var body = await ReadProblemDetailsAsync(context);
        body.GetProperty("detail").GetString().Should().NotContain("password");
    }

    private static ExceptionHandlingMiddleware CreateMiddleware(RequestDelegate next)
    {
        return new ExceptionHandlingMiddleware(next, NullLogger<ExceptionHandlingMiddleware>.Instance);
    }

    private static DefaultHttpContext CreateHttpContext()
    {
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = "/api/test";
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<JsonElement> ReadProblemDetailsAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(context.Response.Body);
        return document.RootElement.Clone();
    }
}
