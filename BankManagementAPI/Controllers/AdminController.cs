using BankManagementAPI.DTOs;
using BankManagementAPI.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankManagementAPI.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("api/Admin/dashboard")]
    [ApiController]
    public class AdminController : ControllerBase
    {
        private readonly IAdminDashboardService _adminDashboardService;

        public AdminController(IAdminDashboardService adminDashboardService)
        {
            _adminDashboardService = adminDashboardService;
        }

        [HttpGet("summary")]
        public async Task<ActionResult<AdminDashboardSummaryDto>> GetSummary()
        {
            var summary = await _adminDashboardService.GetSummaryAsync();

            return Ok(summary);
        }

        [HttpGet("recent-transactions")]
        public async Task<ActionResult<List<AdminRecentTransactionDto>>>
            GetRecentTransactions()
        {
            var transactions = await _adminDashboardService
                .GetRecentTransactionsAsync();

            return Ok(transactions);
        }
    }
}
