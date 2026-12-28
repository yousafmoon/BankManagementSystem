namespace BankManagementAPI.Authorization;

public static class HangfireDashboardAuthentication
{
    public const string Scheme = "HangfireDashboardCookie";
    public const string CookieName = "__Host-BankManagementHangfire";
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(15);
}
