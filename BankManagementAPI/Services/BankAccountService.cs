
using BankManagementAPI.Caching;
using BankManagementAPI.Data;
using BankManagementAPI.DTOs;
using BankManagementAPI.Models;
using BankManagementAPI.Logging;
using BankManagementAPI.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging.Abstractions;

namespace BankManagementAPI.Services
{
    public class BankAccountService : IBankAccountService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<BankAccountService> _logger;
        private readonly IDistributedCache? _cache;

        public BankAccountService(
            ApplicationDbContext context,
            ILogger<BankAccountService>? logger = null,
            IDistributedCache? cache = null)
        {
            _context = context;
            _logger = logger ?? NullLogger<BankAccountService>.Instance;
            _cache = cache;
        }

        // CREATE BANK ACCOUNT
        public async Task<BankAccountResponseDto> CreateAccountAsync(
            BankAccountCreateDto dto)
        {
            // Check whether customer exists
            var customer = await _context.Customers
                .FindAsync(dto.CustomerId);

            if (customer == null)
            {
                throw new Exception("Customer not found.");
            }

            // Create new bank account
            var account = new BankAccount
            {
                AccountType = dto.AccountType,
                AccountNumber = Guid.NewGuid().ToString("N")[..16],
                Balance = 0,
                CustomerId = dto.CustomerId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.BankAccounts.Add(account);

            await _context.SaveChangesAsync();

            await AdminDashboardCache.RemoveSummaryAsync(_cache, _logger);

            _logger.LogInformation(
                LoggingEventIds.AccountCreated,
                "Bank account created with AccountId {AccountId} for CustomerId {CustomerId}",
                account.Id,
                account.CustomerId);

            return new BankAccountResponseDto
            {
                Id = account.Id,
                AccountNumber = account.AccountNumber,
                AccountType = account.AccountType,
                Balance = account.Balance,
                CustomerId = account.CustomerId,
                IsActive = account.IsActive,
                CreatedAt = account.CreatedAt
            };
        }


        // GET ALL ACTIVE BANK ACCOUNTS
        public async Task<List<BankAccountResponseDto>> GetAllAccountsAsync()
        {
            return await _context.BankAccounts
                .AsNoTracking()
                .Where(account => account.IsActive)
                .Select(account => new BankAccountResponseDto
                {
                    Id = account.Id,
                    AccountNumber = account.AccountNumber,
                    AccountType = account.AccountType,
                    Balance = account.Balance,
                    CustomerId = account.CustomerId,
                    IsActive = account.IsActive,
                    CreatedAt = account.CreatedAt
                })
                .ToListAsync();
        }


        // GET ACTIVE BANK ACCOUNT BY ID
        public async Task<BankAccountResponseDto?> GetAccountByIdAsync(int id)
        {
            var account = await _context.BankAccounts
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id && a.IsActive);

            if (account == null)
            {
                return null;
            }

            return new BankAccountResponseDto
            {
                Id = account.Id,
                AccountNumber = account.AccountNumber,
                AccountType = account.AccountType,
                Balance = account.Balance,
                CustomerId = account.CustomerId,
                IsActive = account.IsActive,
                CreatedAt = account.CreatedAt
            };
        }


        // UPDATE BANK ACCOUNT
        public async Task<BankAccountResponseDto?> UpdateAccountAsync(
            int id,
            BankAccountUpdateDto dto)
        {
            var account = await _context.BankAccounts
                .FirstOrDefaultAsync(a => a.Id == id);

            if (account == null || !account.IsActive)
            {
                return null;
            }

            account.AccountType = dto.AccountType;

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                LoggingEventIds.AccountUpdated,
                "Bank account updated with AccountId {AccountId}",
                account.Id);

            return new BankAccountResponseDto
            {
                Id = account.Id,
                AccountNumber = account.AccountNumber,
                AccountType = account.AccountType,
                Balance = account.Balance,
                CustomerId = account.CustomerId,
                IsActive = account.IsActive,
                CreatedAt = account.CreatedAt
            };
        }


        // CLOSE BANK ACCOUNT
        public async Task<bool> CloseAccountAsync(int id)
        {
            var account = await _context.BankAccounts
                .FirstOrDefaultAsync(a => a.Id == id);

            if (account == null || !account.IsActive)
            {
                return false;
            }

            account.IsActive = false;

            await _context.SaveChangesAsync();

            await AdminDashboardCache.RemoveAllAsync(_cache, _logger);

            _logger.LogInformation(
                LoggingEventIds.AccountClosed,
                "Bank account closed with AccountId {AccountId}",
                account.Id);

            return true;
        }

        public async Task<List<BankAccountResponseDto>> GetAccountsByCustomerIdAsync(int customerId)
        {
            return await _context.BankAccounts
                .AsNoTracking()
                .Where(account => account.CustomerId == customerId && account.IsActive)
                .Select(account => new BankAccountResponseDto
                {
                    Id = account.Id,
                    AccountNumber = account.AccountNumber,
                    AccountType = account.AccountType,
                    Balance = account.Balance,
                    CustomerId = account.CustomerId,
                    IsActive = account.IsActive,
                    CreatedAt = account.CreatedAt
                })
                .ToListAsync();
        }
    }
}
