using BankManagementAPI.Caching;
using BankManagementAPI.Data;
using BankManagementAPI.DTOs;
using BankManagementAPI.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace BankManagementAPI.Services
{
    public class AdminDashboardService : IAdminDashboardService
    {
        private const string DepositTransactionType = "Deposit";
        private const string WithdrawalTransactionType = "Withdrawal";

        private readonly ApplicationDbContext _context;
        private readonly IDistributedCache? _cache;
        private readonly ILogger<AdminDashboardService>? _logger;

        public AdminDashboardService(
            ApplicationDbContext context,
            IDistributedCache? cache = null,
            ILogger<AdminDashboardService>? logger = null)
        {
            _context = context;
            _cache = cache;
            _logger = logger;
        }

        public async Task<AdminDashboardSummaryDto> GetSummaryAsync()
        {
            var cached = await AdminDashboardCache.TryGetAsync<AdminDashboardSummaryDto>(
                _cache,
                AdminDashboardCache.SummaryKey,
                _logger);

            if (cached != null)
            {
                return cached;
            }

            var totalCustomers = await _context.Customers
                .AsNoTracking()
                .CountAsync();

            var totalBankAccounts = await _context.BankAccounts
                .AsNoTracking()
                .CountAsync(account => account.IsActive);

            var totalDeposits = await _context.BankTransactions
                .AsNoTracking()
                .Where(transaction =>
                    transaction.TransactionType == DepositTransactionType)
                .SumAsync(transaction => (decimal?)transaction.Amount) ?? 0m;

            var totalWithdrawals = await _context.BankTransactions
                .AsNoTracking()
                .Where(transaction =>
                    transaction.TransactionType == WithdrawalTransactionType)
                .SumAsync(transaction => (decimal?)transaction.Amount) ?? 0m;

            var summary = new AdminDashboardSummaryDto
            {
                TotalCustomers = totalCustomers,
                TotalBankAccounts = totalBankAccounts,
                TotalDeposits = totalDeposits,
                TotalWithdrawals = totalWithdrawals
            };

            await AdminDashboardCache.TrySetAsync(
                _cache,
                AdminDashboardCache.SummaryKey,
                summary,
                _logger);

            return summary;
        }

        public async Task<List<AdminRecentTransactionDto>>
            GetRecentTransactionsAsync()
        {
            var cached = await AdminDashboardCache.TryGetAsync<List<AdminRecentTransactionDto>>(
                _cache,
                AdminDashboardCache.RecentTransactionsKey,
                _logger);

            if (cached != null)
            {
                return cached;
            }

            var transactions = await _context.BankTransactions
                .AsNoTracking()
                .OrderByDescending(transaction => transaction.CreatedAt)
                .ThenByDescending(transaction => transaction.Id)
                .Take(10)
                .Select(transaction => new AdminRecentTransactionDto
                {
                    TransactionId = transaction.Id,
                    AccountNumber = transaction.BankAccount.AccountNumber,
                    TransactionType = transaction.TransactionType,
                    Amount = transaction.Amount,
                    TransactionDate = transaction.CreatedAt
                })
                .ToListAsync();

            await AdminDashboardCache.TrySetAsync(
                _cache,
                AdminDashboardCache.RecentTransactionsKey,
                transactions,
                _logger);

            return transactions;
        }
    }
}
