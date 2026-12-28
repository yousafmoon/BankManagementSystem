using BankManagementAPI.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Hangfire;

namespace BankManagementAPI.Controllers;

[ApiController]
[Route("api/admin/hangfire")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = "Admin")]
public sealed class HangfireTestJobController : ControllerBase
{
    private readonly IBackgroundJobClient _backgroundJobClient;

    public HangfireTestJobController(IBackgroundJobClient backgroundJobClient)
    {
        _backgroundJobClient = backgroundJobClient;
    }

    [HttpPost("test-job")]
    public IActionResult EnqueueTestJob()
    {
        var testRunId = Guid.NewGuid().ToString("N");
        var jobId = _backgroundJobClient.Enqueue<HangfireTestJob>(
            job => job.Execute(testRunId));

        return Accepted(new HangfireTestJobEnqueueResponse(jobId, testRunId));
    }
}

public sealed record HangfireTestJobEnqueueResponse(
    string JobId,
    string TestRunId);
