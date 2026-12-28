using BankManagementAPI.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankManagementAPI.Controllers;

[ApiController]
[Route("api/admin/hangfire")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = "Admin")]
public sealed class HangfireDashboardSessionController : ControllerBase
{
    [HttpPost("session")]
    public async Task<IActionResult> CreateSession()
    {
        var properties = new AuthenticationProperties
        {
            IsPersistent = false,
            AllowRefresh = false,
            ExpiresUtc = DateTimeOffset.UtcNow.Add(
                HangfireDashboardAuthentication.SessionLifetime)
        };

        await HttpContext.SignInAsync(
            HangfireDashboardAuthentication.Scheme,
            User,
            properties);

        Response.Headers.CacheControl = "no-store";
        return NoContent();
    }

    [HttpDelete("session")]
    [AllowAnonymous]
    public async Task<IActionResult> EndSession()
    {
        await HttpContext.SignOutAsync(
            HangfireDashboardAuthentication.Scheme);

        Response.Headers.CacheControl = "no-store";
        return NoContent();
    }
}
