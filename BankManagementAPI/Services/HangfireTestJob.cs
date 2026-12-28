namespace BankManagementAPI.Services;

public sealed class HangfireTestJob
{
    private readonly ILogger<HangfireTestJob> _logger;

    public HangfireTestJob(ILogger<HangfireTestJob> logger)
    {
        _logger = logger;
    }

    public void Execute(string testRunId)
    {
        _logger.LogInformation(
            "HANGFIRE_TEST_JOB_EXECUTED TestRunId={TestRunId}",
            testRunId);
    }
}
