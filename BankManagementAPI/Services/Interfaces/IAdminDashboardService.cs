using BankManagementAPI.DTOs;

namespace BankManagementAPI.Services.Interfaces
{
    public interface IAdminDashboardService
    {
        Task<AdminDashboardSummaryDto> GetSummaryAsync();

        Task<List<AdminRecentTransactionDto>> GetRecentTransactionsAsync();
    }
}
