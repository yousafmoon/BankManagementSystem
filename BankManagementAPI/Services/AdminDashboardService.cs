using BankManagementAPI.Data;
using BankManagementAPI.DTOs;
using BankManagementAPI.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BankManagementAPI.Services
{
    public class AdminDashboardService : IAdminDashboardService
    {
        private const string DepositTransactionType = "Deposit";
        private const string WithdrawalTransactionType = "Withdrawal";

        private readonly ApplicationDbContext _context;

        public AdminDashboardService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<AdminDashboardSummaryDto> GetSummaryAsync()
        {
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

            return new AdminDashboardSummaryDto
            {
                TotalCustomers = totalCustomers,
                TotalBankAccounts = totalBankAccounts,
                TotalDeposits = totalDeposits,
                TotalWithdrawals = totalWithdrawals
            };
        }

        public async Task<List<AdminRecentTransactionDto>>
            GetRecentTransactionsAsync()
        {
            return await _context.BankTransactions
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
        }
    }
}
