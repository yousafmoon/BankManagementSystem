using BankManagementAPI.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text;

namespace BankManagementAPI.Tests;

public class GlobalExceptionHandlingMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_ExecutesNormalRequest()
    {
        var nextCalled = false;
        var middleware = CreateMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = CreateContext("normal-trace-id");

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
    }

    [Fact]
    public async Task InvokeAsync_ReturnsProblemDetailsForUnhandledException()
    {
        var middleware = CreateMiddleware(_ =>
            throw new InvalidOperationException("sensitive exception details"));
        var context = CreateContext("exception-trace-id");

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        var responseBody = await ReadResponseBodyAsync(context);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);
        Assert.Contains("An unexpected error occurred.", responseBody);
    }

    [Fact]
    public async Task InvokeAsync_IncludesTraceIdInProblemDetails()
    {
        const string traceId = "expected-trace-id";
        var middleware = CreateMiddleware(_ =>
            throw new Exception("internal failure"));
        var context = CreateContext(traceId);

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        var responseBody = await ReadResponseBodyAsync(context);

        Assert.Contains(traceId, responseBody);
    }

    [Fact]
    public async Task InvokeAsync_DoesNotExposeExceptionDetails()
    {
        const string sensitiveDetails = "database password and internal stack trace";
        var middleware = CreateMiddleware(_ =>
            throw new Exception(sensitiveDetails));
        var context = CreateContext("safe-error-trace-id");

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        var responseBody = await ReadResponseBodyAsync(context);

        Assert.DoesNotContain(sensitiveDetails, responseBody);
        Assert.Contains("Please try again later.", responseBody);
    }

    [Fact]
    public async Task InvokeAsync_RethrowsExceptionWhenResponseHasStarted()
    {
        var expectedException = new InvalidOperationException("response already started");
        var middleware = CreateMiddleware(_ => throw expectedException);
        var context = CreateContext("started-response-trace-id", responseHasStarted: true);

        var actualException = await Assert.ThrowsAsync<InvalidOperationException>(
            () => middleware.InvokeAsync(context));

        Assert.Same(expectedException, actualException);
    }

    private static GlobalExceptionHandlingMiddleware CreateMiddleware(
        RequestDelegate next)
    {
        return new GlobalExceptionHandlingMiddleware(
            next,
            NullLogger<GlobalExceptionHandlingMiddleware>.Instance);
    }

    private static DefaultHttpContext CreateContext(
        string traceId,
        bool responseHasStarted = false)
    {
        var context = new DefaultHttpContext();
        context.TraceIdentifier = traceId;
        context.Response.Body = new MemoryStream();

        if (responseHasStarted)
        {
            context.Features.Set<IHttpResponseFeature>(
                new StartedHttpResponseFeature());
        }

        return context;
    }

    private static async Task<string> ReadResponseBodyAsync(
        HttpContext context)
    {
        using var reader = new StreamReader(
            context.Response.Body,
            Encoding.UTF8,
            leaveOpen: true);

        return await reader.ReadToEndAsync();
    }

    private sealed class StartedHttpResponseFeature : IHttpResponseFeature
    {
        public int StatusCode { get; set; } = StatusCodes.Status200OK;

        public string? ReasonPhrase { get; set; }

        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();

        public Stream Body { get; set; } = Stream.Null;

        public bool HasStarted => true;

        public void OnStarting(Func<object, Task> callback, object state)
        {
        }

        public void OnCompleted(Func<object, Task> callback, object state)
        {
        }
    }
}
