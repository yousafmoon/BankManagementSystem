
using BankManagementAPI.Caching;
using BankManagementAPI.Data;
using BankManagementAPI.DTOs;
using BankManagementAPI.Models;
using BankManagementAPI.Logging;
using BankManagementAPI.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging.Abstractions;
using System.Runtime.ExceptionServices;

namespace BankManagementAPI.Services
{
    public class BankTransactionService : IBankTransactionService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<BankTransactionService> _logger;
        private readonly IDistributedCache? _cache;

        public BankTransactionService(
            ApplicationDbContext context,
            ILogger<BankTransactionService>? logger = null,
            IDistributedCache? cache = null)
        {
            _context = context;
            _logger = logger ?? NullLogger<BankTransactionService>.Instance;
            _cache = cache;
        }

        // DEPOSIT MONEY
        public async Task<BankTransactionResponseDto?> DepositAsync(
            int accountId,
            DepositRequestDto dto)
        {
            var account = await _context.BankAccounts
                .FirstOrDefaultAsync(a => a.Id == accountId);

            if (account == null)
            {
                _logger.LogWarning(
                    LoggingEventIds.TransactionRejected,
                    "Deposit rejected because the account was not found for AccountId {AccountId}",
                    accountId);
                throw new KeyNotFoundException("Bank account not found.");
            }

            if (!account.IsActive)
            {
                _logger.LogWarning(
                    LoggingEventIds.TransactionRejected,
                    "Deposit rejected because the account is inactive for AccountId {AccountId}",
                    accountId);
                throw new InvalidOperationException(
                    "Cannot deposit into a closed account.");
            }

            if (dto.Amount <= 0)
            {
                _logger.LogWarning(
                    LoggingEventIds.TransactionRejected,
                    "Deposit rejected because the amount was invalid for AccountId {AccountId}",
                    accountId);
                throw new ArgumentException(
                    "Deposit amount must be greater than zero.");
            }

            using var dbTransaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                decimal balanceBefore = account.Balance;

                account.Balance += dto.Amount;

                var transaction = new BankTransaction
                {
                    AccountId = account.Id,
                    TransactionType = "Deposit",
                    Amount = dto.Amount,
                    BalanceBefore = balanceBefore,
                    BalanceAfter = account.Balance,
                    ReferenceNumber = Guid.NewGuid().ToString("N"),
                    CreatedAt = DateTime.UtcNow
                };

                _context.BankTransactions.Add(transaction);

                await _context.SaveChangesAsync();

                await dbTransaction.CommitAsync();

                await AdminDashboardCache.RemoveAllAsync(_cache, _logger);

                _logger.LogInformation(
                    LoggingEventIds.DepositCompleted,
                    "Deposit completed for AccountId {AccountId} with TransactionId {TransactionId}",
                    account.Id,
                    transaction.Id);

                return new BankTransactionResponseDto
                {
                    Id = transaction.Id,
                    AccountId = transaction.AccountId,
                    TransactionType = transaction.TransactionType,
                    Amount = transaction.Amount,
                    BalanceBefore = transaction.BalanceBefore,
                    BalanceAfter = transaction.BalanceAfter,
                    ReferenceNumber = transaction.ReferenceNumber,
                    CreatedAt = transaction.CreatedAt
                };
            }
            catch (Exception exception)
            {
                try
                {
                    await dbTransaction.RollbackAsync();
                }
                catch (Exception rollbackException)
                {
                    _logger.LogCritical(
                        LoggingEventIds.TransactionRollbackFailed,
                        rollbackException,
                        "Deposit rollback failed for AccountId {AccountId}. OriginalErrorType: {OriginalErrorType}",
                        accountId,
                        exception.GetType().Name);
                    ExceptionDispatchInfo.Capture(exception).Throw();
                }
                throw;
            }
        }

        // WITHDRAW MONEY
        public async Task<BankTransactionResponseDto?> WithdrawAsync(
            int accountId,
            WithdrawalRequestDto dto)
        {
            var account = await _context.BankAccounts
                .FirstOrDefaultAsync(a => a.Id == accountId);

            if (account == null)
            {
                _logger.LogWarning(
                    LoggingEventIds.TransactionRejected,
                    "Withdrawal rejected because the account was not found for AccountId {AccountId}",
                    accountId);
                throw new KeyNotFoundException("Bank account not found.");
            }

            if (!account.IsActive)
            {
                _logger.LogWarning(
                    LoggingEventIds.TransactionRejected,
                    "Withdrawal rejected because the account is inactive for AccountId {AccountId}",
                    accountId);
                throw new InvalidOperationException(
                    "Cannot withdraw from a closed account.");
            }

            if (dto.Amount <= 0)
            {
                _logger.LogWarning(
                    LoggingEventIds.TransactionRejected,
                    "Withdrawal rejected because the amount was invalid for AccountId {AccountId}",
                    accountId);
                throw new ArgumentException(
                    "Withdrawal amount must be greater than zero.");
            }

            if (dto.Amount > account.Balance)
            {
                _logger.LogWarning(
                    LoggingEventIds.TransactionRejected,
                    "Withdrawal rejected because the account had insufficient funds for AccountId {AccountId}",
                    accountId);
                throw new InvalidOperationException(
                    "Insufficient balance for this withdrawal.");
            }

            using var dbTransaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                decimal balanceBefore = account.Balance;

                account.Balance -= dto.Amount;

                var transaction = new BankTransaction
                {
                    AccountId = account.Id,
                    TransactionType = "Withdrawal",
                    Amount = dto.Amount,
                    BalanceBefore = balanceBefore,
                    BalanceAfter = account.Balance,
                    ReferenceNumber = Guid.NewGuid().ToString("N"),
                    CreatedAt = DateTime.UtcNow
                };

                _context.BankTransactions.Add(transaction);

                await _context.SaveChangesAsync();

                await dbTransaction.CommitAsync();

                await AdminDashboardCache.RemoveAllAsync(_cache, _logger);

                _logger.LogInformation(
                    LoggingEventIds.WithdrawalCompleted,
                    "Withdrawal completed for AccountId {AccountId} with TransactionId {TransactionId}",
                    account.Id,
                    transaction.Id);

                return new BankTransactionResponseDto
                {
                    Id = transaction.Id,
                    AccountId = transaction.AccountId,
                    TransactionType = transaction.TransactionType,
                    Amount = transaction.Amount,
                    BalanceBefore = transaction.BalanceBefore,
                    BalanceAfter = transaction.BalanceAfter,
                    ReferenceNumber = transaction.ReferenceNumber,
                    CreatedAt = transaction.CreatedAt
                };
            }
            catch (Exception exception)
            {
                try
                {
                    await dbTransaction.RollbackAsync();
                }
                catch (Exception rollbackException)
                {
                    _logger.LogCritical(
                        LoggingEventIds.TransactionRollbackFailed,
                        rollbackException,
                        "Withdrawal rollback failed for AccountId {AccountId}. OriginalErrorType: {OriginalErrorType}",
                        accountId,
                        exception.GetType().Name);
                    ExceptionDispatchInfo.Capture(exception).Throw();
                }
                throw;
            }
        }

        // GET TRANSACTION HISTORY BY ACCOUNT ID
        public async Task<List<BankTransactionResponseDto>>
            GetTransactionsByAccountIdAsync(int accountId)
        {
            var accountExists = await _context.BankAccounts
                .AnyAsync(a => a.Id == accountId);

            if (!accountExists)
            {
                _logger.LogWarning(
                    LoggingEventIds.TransactionRejected,
                    "Transaction history request rejected because the account was not found for AccountId {AccountId}",
                    accountId);
                throw new KeyNotFoundException("Bank account not found.");
            }

            var transactions = await _context.BankTransactions
                .Where(t => t.AccountId == accountId)
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new BankTransactionResponseDto
                {
                    Id = t.Id,
                    AccountId = t.AccountId,
                    TransactionType = t.TransactionType,
                    Amount = t.Amount,
                    BalanceBefore = t.BalanceBefore,
                    BalanceAfter = t.BalanceAfter,
                    ReferenceNumber = t.ReferenceNumber,
                    CreatedAt = t.CreatedAt
                })
                .ToListAsync();

            return transactions;
        }

        // GET RECENT CUSTOMER TRANSACTION HISTORY
        public async Task<List<BankTransactionResponseDto>>
            GetTransactionsByCustomerIdAsync(
                int customerId,
                int limit = 20)
        {
            limit = Math.Clamp(limit, 1, 20);

            return await _context.BankTransactions
                .AsNoTracking()
                .Where(t =>
                    t.BankAccount.CustomerId == customerId &&
                    t.BankAccount.IsActive)
                .OrderByDescending(t => t.CreatedAt)
                .Take(limit)
                .Select(t => new BankTransactionResponseDto
                {
                    Id = t.Id,
                    AccountId = t.AccountId,
                    TransactionType = t.TransactionType,
                    Amount = t.Amount,
                    BalanceBefore = t.BalanceBefore,
                    BalanceAfter = t.BalanceAfter,
                    ReferenceNumber = t.ReferenceNumber,
                    CreatedAt = t.CreatedAt
                })
                .ToListAsync();
        }

        // TRANSFER MONEY BETWEEN TWO ACCOUNTS
        public async Task<List<BankTransactionResponseDto>> TransferAsync(
            int senderAccountId,
            TransferRequestDto dto)
        {
            if (dto.Amount <= 0)
            {
                _logger.LogWarning(
                    LoggingEventIds.TransactionRejected,
                    "Transfer rejected because the amount was invalid for AccountId {AccountId}",
                    senderAccountId);
                throw new InvalidOperationException(
                    "Transfer amount must be greater than zero.");
            }

            if (senderAccountId == dto.ReceiverAccountId)
            {
                _logger.LogWarning(
                    LoggingEventIds.TransactionRejected,
                    "Transfer rejected because sender and receiver accounts matched for AccountId {AccountId}",
                    senderAccountId);
                throw new InvalidOperationException(
                    "Cannot transfer money to the same account.");
            }

            using var dbTransaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // Find sender account
                var sender = await _context.BankAccounts
                    .FirstOrDefaultAsync(a => a.Id == senderAccountId);

                // Find receiver account
                var receiver = await _context.BankAccounts
                    .FirstOrDefaultAsync(a => a.Id == dto.ReceiverAccountId);

                if (sender == null || receiver == null)
                {
                    throw new KeyNotFoundException(
                        "Sender or receiver account was not found.");
                }

                // Check both accounts are active
                if (!sender.IsActive || !receiver.IsActive)
                {
                    throw new InvalidOperationException(
                        "Both accounts must be active.");
                }

                // Check sender balance
                if (sender.Balance < dto.Amount)
                {
                    throw new InvalidOperationException(
                        "Insufficient balance for this transfer.");
                }

                // Store previous balances
                decimal senderBalanceBefore = sender.Balance;
                decimal receiverBalanceBefore = receiver.Balance;

                // Update both balances
                sender.Balance -= dto.Amount;
                receiver.Balance += dto.Amount;

                // Generate one reference for both records
                string referenceNumber = Guid.NewGuid().ToString("N");
                DateTime transactionDate = DateTime.UtcNow;

                // Sender transaction record
                var senderTransaction = new BankTransaction
                {
                    AccountId = sender.Id,
                    TransactionType = "TransferOut",
                    Amount = dto.Amount,
                    BalanceBefore = senderBalanceBefore,
                    BalanceAfter = sender.Balance,
                    ReferenceNumber = referenceNumber,
                    CreatedAt = transactionDate
                };

                // Receiver transaction record
                var receiverTransaction = new BankTransaction
                {
                    AccountId = receiver.Id,
                    TransactionType = "TransferIn",
                    Amount = dto.Amount,
                    BalanceBefore = receiverBalanceBefore,
                    BalanceAfter = receiver.Balance,
                    ReferenceNumber = referenceNumber,
                    CreatedAt = transactionDate
                };

                // Add both transaction records
                _context.BankTransactions.AddRange(
                    senderTransaction,
                    receiverTransaction);

                // Save account changes and transaction records
                await _context.SaveChangesAsync();

                // Commit all changes together
                await dbTransaction.CommitAsync();

                await AdminDashboardCache.RemoveAllAsync(_cache, _logger);

                _logger.LogInformation(
                    LoggingEventIds.TransferCompleted,
                    "Transfer completed for sender AccountId {SenderAccountId} with receiver AccountId {ReceiverAccountId}",
                    sender.Id,
                    receiver.Id);

                // Return both transaction records
                return new List<BankTransactionResponseDto>
                {
                    new BankTransactionResponseDto
                    {
                        Id = senderTransaction.Id,
                        AccountId = senderTransaction.AccountId,
                        TransactionType = senderTransaction.TransactionType,
                        Amount = senderTransaction.Amount,
                        BalanceBefore = senderTransaction.BalanceBefore,
                        BalanceAfter = senderTransaction.BalanceAfter,
                        ReferenceNumber = senderTransaction.ReferenceNumber,
                        CreatedAt = senderTransaction.CreatedAt
                    },
                    new BankTransactionResponseDto
                    {
                        Id = receiverTransaction.Id,
                        AccountId = receiverTransaction.AccountId,
                        TransactionType = receiverTransaction.TransactionType,
                        Amount = receiverTransaction.Amount,
                        BalanceBefore = receiverTransaction.BalanceBefore,
                        BalanceAfter = receiverTransaction.BalanceAfter,
                        ReferenceNumber = receiverTransaction.ReferenceNumber,
                        CreatedAt = receiverTransaction.CreatedAt
                    }
                };
            }
            catch (Exception exception)
            {
                try
                {
                    await dbTransaction.RollbackAsync();
                }
                catch (Exception rollbackException)
                {
                    _logger.LogCritical(
                        LoggingEventIds.TransactionRollbackFailed,
                        rollbackException,
                        "Transfer rollback failed for sender AccountId {SenderAccountId} and receiver AccountId {ReceiverAccountId}. OriginalErrorType: {OriginalErrorType}",
                        senderAccountId,
                        dto.ReceiverAccountId,
                        exception.GetType().Name);
                    ExceptionDispatchInfo.Capture(exception).Throw();
                }
                throw;
            }
        }
    }
}
