using Hangfire.AspNetCore;
using Hangfire.Dashboard;
using Microsoft.AspNetCore.Authentication;

namespace BankManagementAPI.Authorization;

public sealed class HangfireDashboardAuthorizationFilter
    : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        var authentication = httpContext
            .AuthenticateAsync(HangfireDashboardAuthentication.Scheme)
            .GetAwaiter()
            .GetResult();

        return authentication.Succeeded &&
            authentication.Principal?.IsInRole("Admin") == true;
    }
}
