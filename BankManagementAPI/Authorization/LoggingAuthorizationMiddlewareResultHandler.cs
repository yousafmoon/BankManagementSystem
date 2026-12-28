using BankManagementAPI.Logging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace BankManagementAPI.Authorization;

public sealed class LoggingAuthorizationMiddlewareResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler;
    private readonly ILogger<LoggingAuthorizationMiddlewareResultHandler> _logger;

    public LoggingAuthorizationMiddlewareResultHandler(
        ILogger<LoggingAuthorizationMiddlewareResultHandler> logger)
    {
        _defaultHandler = new AuthorizationMiddlewareResultHandler();
        _logger = logger;
    }

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden)
        {
            _logger.LogWarning(
                LoggingEventIds.AuthorizationDenied,
                "Authorization denied for {Method}",
                context.Request.Method);
        }
        else if (authorizeResult.Challenged)
        {
            _logger.LogWarning(
                LoggingEventIds.AuthorizationChallenged,
                "Authentication challenge for {Method}",
                context.Request.Method);
        }

        await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
    }
}
