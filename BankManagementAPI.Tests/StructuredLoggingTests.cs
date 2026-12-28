using BankManagementAPI.Logging;
using BankManagementAPI.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace BankManagementAPI.Tests;

public class StructuredLoggingTests
{
    [Fact]
    public async Task GlobalExceptionMiddleware_LogsUnhandledExceptionOnceAndScopesTraceId()
    {
        var logger = new CaptureLogger<GlobalExceptionHandlingMiddleware>();
        var middleware = new GlobalExceptionHandlingMiddleware(
            _ => throw new InvalidOperationException("secret internal detail"),
            logger);
        var context = new DefaultHttpContext();
        context.TraceIdentifier = "trace-123";
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        var log = Assert.Single(logger.Entries);
        Assert.Equal(LoggingEventIds.UnhandledRequest, log.EventId);
        
        var traceScope = Assert.Single(logger.Scopes)
            .ToDictionary(item => item.Key, item => item.Value);
        Assert.Equal("trace-123", traceScope["TraceId"]);
        Assert.DoesNotContain("secret internal detail", log.Message);
    }

    [Fact]
    public void LoggingEventIds_AreStableAndUnique()
    {
        var eventIds = new[]
        {
            LoggingEventIds.UnhandledRequest,
            LoggingEventIds.AuthenticationFailed,
            LoggingEventIds.TokenValidationFailed,
            LoggingEventIds.AuthorizationDenied,
            LoggingEventIds.RegistrationSucceeded,
            LoggingEventIds.LoginSucceeded,
            LoggingEventIds.CustomerCreated,
            LoggingEventIds.AccountCreated,
            LoggingEventIds.DepositCompleted,
            LoggingEventIds.WithdrawalCompleted,
            LoggingEventIds.TransferCompleted,
            LoggingEventIds.BeneficiaryCreated,
            LoggingEventIds.AiOperationCompleted,
            LoggingEventIds.DocumentOperationCompleted,
            LoggingEventIds.EmailOperationCompleted
        };

        Assert.Equal(
            eventIds.Length,
            eventIds.Select(eventId => eventId.Id).Distinct().Count());
        Assert.All(eventIds, eventId => Assert.False(string.IsNullOrWhiteSpace(eventId.Name)));
    }

    [Fact]
    public void LoggingEventIds_UseTheirAssignedCategoryRanges()
    {
        AssertCategory(LoggingEventIds.AuthenticationFailed, 1000, 1099);
        AssertCategory(LoggingEventIds.LoginSucceeded, 1000, 1099);
        AssertCategory(LoggingEventIds.AuthorizationDenied, 1100, 1199);
        AssertCategory(LoggingEventIds.CustomerCreated, 1200, 1299);
        AssertCategory(LoggingEventIds.AccountCreated, 1300, 1399);
        AssertCategory(LoggingEventIds.DepositCompleted, 1400, 1499);
        AssertCategory(LoggingEventIds.BeneficiaryCreated, 1500, 1599);
        AssertCategory(LoggingEventIds.DocumentOperationCompleted, 1600, 1699);
        AssertCategory(LoggingEventIds.AiOperationCompleted, 1700, 1799);
        AssertCategory(LoggingEventIds.EmailOperationCompleted, 1800, 1899);
        AssertCategory(LoggingEventIds.UnhandledRequest, 1900, 1999);
    }

    private static void AssertCategory(EventId eventId, int minimum, int maximum)
    {
        Assert.InRange(eventId.Id, minimum, maximum);
    }

    private sealed class CaptureLogger<T> : ILogger<T>
    {
        public List<LogEntry> Entries { get; } = [];

        public List<IReadOnlyList<KeyValuePair<string, object?>>> Scopes { get; } = [];

        public IDisposable BeginScope<TState>(TState state)
            where TState : notnull
        {
            if (state is IEnumerable<KeyValuePair<string, object?>> values)
            {
                Scopes.Add(values.ToList());
            }

            return NoopScope.Instance;
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(new LogEntry(
                logLevel,
                eventId,
                formatter(state, exception)));
        }

        public sealed record LogEntry(
            LogLevel Level,
            EventId EventId,
            string Message);

        private sealed class NoopScope : IDisposable
        {
            public static NoopScope Instance { get; } = new();

            public void Dispose()
            {
            }
        }
    }
}
