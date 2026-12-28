using BankManagementAPI.Controllers;
using BankManagementAPI.Services;
using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Reflection;

namespace BankManagementAPI.Tests;

public sealed class HangfireTestJobTests
{
    [Fact]
    public void Execute_LogsExecutionMessageWithTestRunId()
    {
        var logger = new RecordingLogger<HangfireTestJob>();
        var job = new HangfireTestJob(logger);
        const string testRunId = "run-123";

        job.Execute(testRunId);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Information, entry.LogLevel);
        Assert.Equal(
            "HANGFIRE_TEST_JOB_EXECUTED TestRunId=run-123",
            entry.Message);
    }

    [Fact]
    public void EnqueueTestJob_ReturnsAcceptedAndEnqueuesJobWithMatchingTestRunId()
    {
        var backgroundJobClient = new RecordingBackgroundJobClient();
        var controller = new HangfireTestJobController(backgroundJobClient);

        var accepted = Assert.IsType<AcceptedResult>(controller.EnqueueTestJob());
        var response = Assert.IsType<HangfireTestJobEnqueueResponse>(accepted.Value);
        var enqueuedJob = Assert.IsType<Job>(backgroundJobClient.CreatedJob);
        var state = Assert.IsType<EnqueuedState>(backgroundJobClient.CreatedState);

        Assert.Equal(202, accepted.StatusCode);
        Assert.Equal("hangfire-job-123", response.JobId);
        Assert.True(Guid.TryParseExact(response.TestRunId, "N", out _));
        Assert.Equal(typeof(HangfireTestJob), enqueuedJob.Type);
        Assert.Equal(nameof(HangfireTestJob.Execute), enqueuedJob.Method.Name);
        Assert.Equal(response.TestRunId, Assert.IsType<string>(enqueuedJob.Args[0]));
        Assert.Equal("default", state.Queue);
    }

    [Fact]
    public void EnqueueTestJobEndpoint_RequiresAdminJwtAuthorization()
    {
        var authorization = typeof(HangfireTestJobController)
            .GetCustomAttribute<AuthorizeAttribute>();
        var route = typeof(HangfireTestJobController)
            .GetCustomAttribute<RouteAttribute>();
        var post = typeof(HangfireTestJobController)
            .GetMethod(nameof(HangfireTestJobController.EnqueueTestJob))!
            .GetCustomAttribute<HttpPostAttribute>();

        Assert.NotNull(authorization);
        Assert.Equal(JwtBearerDefaults.AuthenticationScheme, authorization.AuthenticationSchemes);
        Assert.Equal("Admin", authorization.Roles);
        Assert.Equal("api/admin/hangfire", route?.Template);
        Assert.Equal("test-job", post?.Template);
    }

    private sealed class RecordingBackgroundJobClient : IBackgroundJobClient
    {
        public Job? CreatedJob { get; private set; }
        public IState? CreatedState { get; private set; }

        public string Create(Job job, IState state)
        {
            CreatedJob = job;
            CreatedState = state;
            return "hangfire-job-123";
        }

        public bool ChangeState(
            string jobId,
            IState state,
            string? expectedState)
        {
            return true;
        }
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<LogEntry> Entries { get; } = new();

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(new LogEntry(logLevel, formatter(state, exception)));
        }
    }

    private sealed record LogEntry(LogLevel LogLevel, string Message);
}
