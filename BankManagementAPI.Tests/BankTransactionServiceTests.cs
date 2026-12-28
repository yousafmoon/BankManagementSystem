using BankManagementAPI.Data;
using BankManagementAPI.DTOs;
using BankManagementAPI.Models;
using BankManagementAPI.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Distributed;

namespace BankManagementAPI.Tests;

public class BankTransactionServiceTests
{
    [Fact]
    public async Task DepositAsync_IncreasesBalance_AndCreatesTransaction()
    {
        await using var database = await CreateDatabaseAsync();
        var account = await AddAccountAsync(database.Context, 100m);
        var service = new BankTransactionService(database.Context);

        var result = await service.DepositAsync(account.Id, new DepositRequestDto { Amount = 50m });
        var savedAccount = await database.Context.BankAccounts.SingleAsync(a => a.Id == account.Id);
        var transaction = await database.Context.BankTransactions.SingleAsync();

        Assert.NotNull(result);
        Assert.Equal(account.Id, result.AccountId);
        Assert.Equal("Deposit", result.TransactionType);
        Assert.Equal(50m, result.Amount);
        Assert.Equal(100m, result.BalanceBefore);
        Assert.Equal(150m, result.BalanceAfter);
        Assert.Equal(150m, savedAccount.Balance);
        Assert.Equal(result.ReferenceNumber, transaction.ReferenceNumber);
    }

    [Fact]
    public async Task DepositAsync_RejectsMissingClosedAndNonPositiveOperations()
    {
        await using var database = await CreateDatabaseAsync();
        var closedAccount = await AddAccountAsync(database.Context, 0m, false);
        var activeAccount = await AddAccountAsync(database.Context, 0m);
        var service = new BankTransactionService(database.Context);

        var missingException = await Assert.ThrowsAsync<KeyNotFoundException>(() => service.DepositAsync(999, new DepositRequestDto { Amount = 10m }));
        var closedException = await Assert.ThrowsAsync<InvalidOperationException>(() => service.DepositAsync(closedAccount.Id, new DepositRequestDto { Amount = 10m }));
        var amountException = await Assert.ThrowsAsync<ArgumentException>(() => service.DepositAsync(activeAccount.Id, new DepositRequestDto { Amount = 0m }));

        Assert.Equal("Bank account not found.", missingException.Message);
        Assert.Equal("Cannot deposit into a closed account.", closedException.Message);
        Assert.Equal("Deposit amount must be greater than zero.", amountException.Message);
        Assert.Empty(await database.Context.BankTransactions.ToListAsync());
    }

    [Fact]
    public async Task WithdrawAsync_DecreasesBalance_AndCreatesTransaction()
    {
        await using var database = await CreateDatabaseAsync();
        var account = await AddAccountAsync(database.Context, 100m);
        var service = new BankTransactionService(database.Context);

        var result = await service.WithdrawAsync(account.Id, new WithdrawalRequestDto { Amount = 40m });
        var savedAccount = await database.Context.BankAccounts.SingleAsync(a => a.Id == account.Id);
        var transaction = await database.Context.BankTransactions.SingleAsync();

        Assert.NotNull(result);
        Assert.Equal("Withdrawal", result.TransactionType);
        Assert.Equal(40m, result.Amount);
        Assert.Equal(100m, result.BalanceBefore);
        Assert.Equal(60m, result.BalanceAfter);
        Assert.Equal(60m, savedAccount.Balance);
        Assert.Equal("Withdrawal", transaction.TransactionType);
    }

    [Fact]
    public async Task WithdrawAsync_RejectsInsufficientBalance_WithoutChangingDatabase()
    {
        await using var database = await CreateDatabaseAsync();
        var account = await AddAccountAsync(database.Context, 25m);
        var service = new BankTransactionService(database.Context);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.WithdrawAsync(account.Id, new WithdrawalRequestDto { Amount = 30m }));
        var savedAccount = await database.Context.BankAccounts.SingleAsync(a => a.Id == account.Id);

        Assert.Equal("Insufficient balance for this withdrawal.", exception.Message);
        Assert.Equal(25m, savedAccount.Balance);
        Assert.Empty(await database.Context.BankTransactions.ToListAsync());
    }

    [Fact]
    public async Task GetTransactionsByAccountIdAsync_ReturnsAccountHistory_AndRejectsMissingAccount()
    {
        await using var database = await CreateDatabaseAsync();
        var account = await AddAccountAsync(database.Context, 100m);
        var service = new BankTransactionService(database.Context);
        await service.DepositAsync(account.Id, new DepositRequestDto { Amount = 25m });
        await service.WithdrawAsync(account.Id, new WithdrawalRequestDto { Amount = 10m });

        var result = await service.GetTransactionsByAccountIdAsync(account.Id);
        var missingException = await Assert.ThrowsAsync<KeyNotFoundException>(() => service.GetTransactionsByAccountIdAsync(999));

        Assert.Equal(2, result.Count);
        Assert.Contains(result, transaction => transaction.TransactionType == "Deposit" && transaction.BalanceAfter == 125m);
        Assert.Contains(result, transaction => transaction.TransactionType == "Withdrawal" && transaction.BalanceAfter == 115m);
        Assert.Equal("Bank account not found.", missingException.Message);
    }

    [Fact]
    public async Task GetTransactionsByCustomerIdAsync_ReturnsOnlyCustomerAccountsAndLimitsResults()
    {
        await using var database = await CreateDatabaseAsync();

        var customerOne = new Customer
        {
            FirstName = "Customer",
            LastName = "One",
            Email = "one@example.com"
        };
        var customerTwo = new Customer
        {
            FirstName = "Customer",
            LastName = "Two",
            Email = "two@example.com"
        };
        database.Context.Customers.AddRange(customerOne, customerTwo);
        await database.Context.SaveChangesAsync();

        var accountOne = new BankAccount
        {
            AccountNumber = "ONE-CHECKING",
            AccountType = "Checking",
            Balance = 1000m,
            CustomerId = customerOne.Id,
            IsActive = true
        };
        var accountTwo = new BankAccount
        {
            AccountNumber = "TWO-CHECKING",
            AccountType = "Checking",
            Balance = 2000m,
            CustomerId = customerTwo.Id,
            IsActive = true
        };
        var inactiveAccount = new BankAccount
        {
            AccountNumber = "ONE-CLOSED",
            AccountType = "Savings",
            Balance = 300m,
            CustomerId = customerOne.Id,
            IsActive = false
        };
        database.Context.BankAccounts.AddRange(accountOne, accountTwo, inactiveAccount);
        await database.Context.SaveChangesAsync();

        for (var index = 1; index <= 25; index++)
        {
            database.Context.BankTransactions.Add(new BankTransaction
            {
                AccountId = accountOne.Id,
                TransactionType = "Deposit",
                Amount = index,
                BalanceBefore = 1000m,
                BalanceAfter = 1000m + index,
                ReferenceNumber = $"ONE-{index}",
                CreatedAt = DateTime.UtcNow.AddMinutes(index)
            });
        }

        database.Context.BankTransactions.AddRange(
            new BankTransaction
            {
                AccountId = accountTwo.Id,
                TransactionType = "Withdrawal",
                Amount = 999m,
                BalanceBefore = 2000m,
                BalanceAfter = 1001m,
                ReferenceNumber = "TWO-PRIVATE",
                CreatedAt = DateTime.UtcNow.AddMinutes(100)
            },
            new BankTransaction
            {
                AccountId = inactiveAccount.Id,
                TransactionType = "Deposit",
                Amount = 300m,
                BalanceBefore = 0m,
                BalanceAfter = 300m,
                ReferenceNumber = "ONE-INACTIVE",
                CreatedAt = DateTime.UtcNow.AddMinutes(101)
            });
        await database.Context.SaveChangesAsync();

        var service = new BankTransactionService(database.Context);

        var customerOneResult =
            await service.GetTransactionsByCustomerIdAsync(customerOne.Id);
        var customerTwoResult =
            await service.GetTransactionsByCustomerIdAsync(customerTwo.Id);

        Assert.Equal(20, customerOneResult.Count);
        Assert.Single(customerTwoResult);
        Assert.All(customerOneResult, transaction =>
            Assert.Equal(accountOne.Id, transaction.AccountId));
        Assert.DoesNotContain(customerOneResult, transaction =>
            transaction.ReferenceNumber == "TWO-PRIVATE" ||
            transaction.ReferenceNumber == "ONE-INACTIVE");
        Assert.Equal(accountTwo.Id, customerTwoResult[0].AccountId);
        Assert.True(customerOneResult
            .Select(transaction => transaction.CreatedAt)
            .SequenceEqual(customerOneResult
                .Select(transaction => transaction.CreatedAt)
                .OrderByDescending(createdAt => createdAt)));
    }

    [Fact]
    public async Task TransferAsync_MovesMoney_AndCreatesMatchingTransferRecords()
    {
        await using var database = await CreateDatabaseAsync();
        var sender = await AddAccountAsync(database.Context, 200m);
        var receiver = await AddAccountAsync(database.Context, 25m);
        var service = new BankTransactionService(database.Context);

        var result = await service.TransferAsync(sender.Id, new TransferRequestDto { ReceiverAccountId = receiver.Id, Amount = 75m });
        var savedSender = await database.Context.BankAccounts.SingleAsync(a => a.Id == sender.Id);
        var savedReceiver = await database.Context.BankAccounts.SingleAsync(a => a.Id == receiver.Id);
        var transactions = await database.Context.BankTransactions.OrderBy(t => t.Id).ToListAsync();

        Assert.Equal(2, result.Count);
        Assert.Equal(125m, savedSender.Balance);
        Assert.Equal(100m, savedReceiver.Balance);
        Assert.Equal("TransferOut", result[0].TransactionType);
        Assert.Equal("TransferIn", result[1].TransactionType);
        Assert.Equal(sender.Id, result[0].AccountId);
        Assert.Equal(receiver.Id, result[1].AccountId);
        Assert.Equal(200m, result[0].BalanceBefore);
        Assert.Equal(125m, result[0].BalanceAfter);
        Assert.Equal(25m, result[1].BalanceBefore);
        Assert.Equal(100m, result[1].BalanceAfter);
        Assert.Equal(result[0].ReferenceNumber, result[1].ReferenceNumber);
        Assert.Equal(2, transactions.Count);
    }

    [Fact]
    public async Task TransferAsync_RejectsSameAccountAndNonPositiveAmount()
    {
        await using var database = await CreateDatabaseAsync();
        var account = await AddAccountAsync(database.Context, 100m);
        var service = new BankTransactionService(database.Context);

        var sameAccountException = await Assert.ThrowsAsync<InvalidOperationException>(() => service.TransferAsync(account.Id, new TransferRequestDto { ReceiverAccountId = account.Id, Amount = 10m }));
        var amountException = await Assert.ThrowsAsync<InvalidOperationException>(() => service.TransferAsync(account.Id, new TransferRequestDto { ReceiverAccountId = 999, Amount = 0m }));

        Assert.Equal("Cannot transfer money to the same account.", sameAccountException.Message);
        Assert.Equal("Transfer amount must be greater than zero.", amountException.Message);
        Assert.Empty(await database.Context.BankTransactions.ToListAsync());
    }

    [Fact]
    public async Task TransferAsync_RejectsInsufficientOrInactiveAccounts_WithoutChangingBalances()
    {
        await using var database = await CreateDatabaseAsync();
        var sender = await AddAccountAsync(database.Context, 50m);
        var receiver = await AddAccountAsync(database.Context, 10m);
        var inactiveReceiver = await AddAccountAsync(database.Context, 10m, false);
        var service = new BankTransactionService(database.Context);

        var insufficientException = await Assert.ThrowsAsync<InvalidOperationException>(() => service.TransferAsync(sender.Id, new TransferRequestDto { ReceiverAccountId = receiver.Id, Amount = 60m }));
        var inactiveException = await Assert.ThrowsAsync<InvalidOperationException>(() => service.TransferAsync(sender.Id, new TransferRequestDto { ReceiverAccountId = inactiveReceiver.Id, Amount = 10m }));
        var savedSender = await database.Context.BankAccounts.SingleAsync(a => a.Id == sender.Id);
        var savedReceiver = await database.Context.BankAccounts.SingleAsync(a => a.Id == receiver.Id);

        Assert.Equal("Insufficient balance for this transfer.", insufficientException.Message);
        Assert.Equal("Both accounts must be active.", inactiveException.Message);
        Assert.Equal(50m, savedSender.Balance);
        Assert.Equal(10m, savedReceiver.Balance);
        Assert.Empty(await database.Context.BankTransactions.ToListAsync());
    }

    [Fact]
    public async Task DepositAsync_InvalidatesDashboardCachesAfterCommit()
    {
        var events = new List<string>();
        await using var database = await CreateDatabaseAsync(
            new RecordingTransactionInterceptor(events));
        var account = await AddAccountAsync(database.Context, 100m);
        events.Clear();
        var cache = new TestDistributedCache(events);
        var service = new BankTransactionService(database.Context, cache: cache);

        await service.DepositAsync(account.Id, new DepositRequestDto { Amount = 25m });

        Assert.Contains("admin-dashboard:summary", cache.RemovedKeys);
        Assert.Contains("admin-dashboard:recent-transactions", cache.RemovedKeys);
        AssertCacheInvalidationFollowsCommit(events);
    }

    [Fact]
    public async Task WithdrawalAsync_InvalidatesDashboardCachesAfterCommit()
    {
        var events = new List<string>();
        await using var database = await CreateDatabaseAsync(
            new RecordingTransactionInterceptor(events));
        var account = await AddAccountAsync(database.Context, 100m);
        events.Clear();
        var cache = new TestDistributedCache(events);
        var service = new BankTransactionService(database.Context, cache: cache);

        await service.WithdrawAsync(account.Id, new WithdrawalRequestDto { Amount = 25m });

        Assert.Contains("admin-dashboard:summary", cache.RemovedKeys);
        Assert.Contains("admin-dashboard:recent-transactions", cache.RemovedKeys);
        AssertCacheInvalidationFollowsCommit(events);
    }

    [Fact]
    public async Task TransferAsync_InvalidatesDashboardCachesAfterCommit()
    {
        var events = new List<string>();
        await using var database = await CreateDatabaseAsync(
            new RecordingTransactionInterceptor(events));
        var sender = await AddAccountAsync(database.Context, 100m);
        var receiver = await AddAccountAsync(database.Context, 50m);
        events.Clear();
        var cache = new TestDistributedCache(events);
        var service = new BankTransactionService(database.Context, cache: cache);

        await service.TransferAsync(sender.Id, new TransferRequestDto
        {
            ReceiverAccountId = receiver.Id,
            Amount = 25m
        });

        Assert.Contains("admin-dashboard:summary", cache.RemovedKeys);
        Assert.Contains("admin-dashboard:recent-transactions", cache.RemovedKeys);
        AssertCacheInvalidationFollowsCommit(events);
    }

    [Fact]
    public async Task RejectedTransactionDoesNotInvalidateDashboardCaches()
    {
        await using var database = await CreateDatabaseAsync();
        var account = await AddAccountAsync(database.Context, 10m);
        var cache = new TestDistributedCache();
        var service = new BankTransactionService(database.Context, cache: cache);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.WithdrawAsync(account.Id,
                new WithdrawalRequestDto { Amount = 20m }));

        Assert.Empty(cache.RemovedKeys);
    }

    [Fact]
    public async Task DepositAsync_RollsBackWithoutInvalidatingCaches_WhenCommitFails()
    {
        var failureInterceptor = new FailingTransactionCommitInterceptor();
        await using var database = await CreateDatabaseAsync(failureInterceptor);
        var account = await AddAccountAsync(database.Context, 100m);
        var cache = new TestDistributedCache();
        var service = new BankTransactionService(database.Context, cache: cache);
        failureInterceptor.FailNextCommit = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.DepositAsync(account.Id, new DepositRequestDto { Amount = 25m }));

        database.Context.ChangeTracker.Clear();
        var savedAccount = await database.Context.BankAccounts.SingleAsync();
        Assert.Equal(100m, savedAccount.Balance);
        Assert.Empty(await database.Context.BankTransactions.ToListAsync());
        Assert.Empty(cache.RemovedKeys);
    }

    [Fact]
    public async Task WithdrawalAsync_RollsBackWithoutInvalidatingCaches_WhenCommitFails()
    {
        var failureInterceptor = new FailingTransactionCommitInterceptor();
        await using var database = await CreateDatabaseAsync(failureInterceptor);
        var account = await AddAccountAsync(database.Context, 100m);
        var cache = new TestDistributedCache();
        var service = new BankTransactionService(database.Context, cache: cache);
        failureInterceptor.FailNextCommit = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.WithdrawAsync(account.Id,
                new WithdrawalRequestDto { Amount = 25m }));

        database.Context.ChangeTracker.Clear();
        var savedAccount = await database.Context.BankAccounts.SingleAsync();
        Assert.Equal(100m, savedAccount.Balance);
        Assert.Empty(await database.Context.BankTransactions.ToListAsync());
        Assert.Empty(cache.RemovedKeys);
    }

    [Fact]
    public async Task TransferAsync_RollsBackWithoutInvalidatingCaches_WhenCommitFails()
    {
        var failureInterceptor = new FailingTransactionCommitInterceptor();
        await using var database = await CreateDatabaseAsync(failureInterceptor);
        var sender = await AddAccountAsync(database.Context, 100m);
        var receiver = await AddAccountAsync(database.Context, 50m);
        var cache = new TestDistributedCache();
        var service = new BankTransactionService(database.Context, cache: cache);
        failureInterceptor.FailNextCommit = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.TransferAsync(sender.Id, new TransferRequestDto
            {
                ReceiverAccountId = receiver.Id,
                Amount = 25m
            }));

        database.Context.ChangeTracker.Clear();
        var savedSender = await database.Context.BankAccounts
            .SingleAsync(account => account.Id == sender.Id);
        var savedReceiver = await database.Context.BankAccounts
            .SingleAsync(account => account.Id == receiver.Id);
        Assert.Equal(100m, savedSender.Balance);
        Assert.Equal(50m, savedReceiver.Balance);
        Assert.Empty(await database.Context.BankTransactions.ToListAsync());
        Assert.Empty(cache.RemovedKeys);
    }

    [Fact]
    public async Task DepositAsync_RedisRemovalFailureDoesNotFailCommittedOperation()
    {
        await using var database = await CreateDatabaseAsync();
        var account = await AddAccountAsync(database.Context, 100m);
        var cache = new TestDistributedCache { ThrowOnRemove = true };
        var service = new BankTransactionService(database.Context, cache: cache);

        var result = await service.DepositAsync(account.Id,
            new DepositRequestDto { Amount = 25m });

        Assert.NotNull(result);
        database.Context.ChangeTracker.Clear();
        Assert.Equal(125m,
            (await database.Context.BankAccounts.SingleAsync()).Balance);
        Assert.Equal("Deposit",
            (await database.Context.BankTransactions.SingleAsync()).TransactionType);
    }

    [Fact]
    public async Task WithdrawalAsync_RedisRemovalFailureDoesNotFailCommittedOperation()
    {
        await using var database = await CreateDatabaseAsync();
        var account = await AddAccountAsync(database.Context, 100m);
        var cache = new TestDistributedCache { ThrowOnRemove = true };
        var service = new BankTransactionService(database.Context, cache: cache);

        var result = await service.WithdrawAsync(account.Id,
            new WithdrawalRequestDto { Amount = 25m });

        Assert.NotNull(result);
        database.Context.ChangeTracker.Clear();
        Assert.Equal(75m,
            (await database.Context.BankAccounts.SingleAsync()).Balance);
        Assert.Equal("Withdrawal",
            (await database.Context.BankTransactions.SingleAsync()).TransactionType);
    }

    [Fact]
    public async Task TransferAsync_RedisRemovalFailureDoesNotFailCommittedOperation()
    {
        await using var database = await CreateDatabaseAsync();
        var sender = await AddAccountAsync(database.Context, 100m);
        var receiver = await AddAccountAsync(database.Context, 50m);
        var cache = new TestDistributedCache { ThrowOnRemove = true };
        var service = new BankTransactionService(database.Context, cache: cache);

        var result = await service.TransferAsync(sender.Id, new TransferRequestDto
        {
            ReceiverAccountId = receiver.Id,
            Amount = 25m
        });

        Assert.Equal(2, result.Count);
        database.Context.ChangeTracker.Clear();
        Assert.Equal(75m, (await database.Context.BankAccounts
            .SingleAsync(account => account.Id == sender.Id)).Balance);
        Assert.Equal(75m, (await database.Context.BankAccounts
            .SingleAsync(account => account.Id == receiver.Id)).Balance);
        Assert.Equal(2, await database.Context.BankTransactions.CountAsync());
    }

    private static void AssertCacheInvalidationFollowsCommit(
        List<string> events)
    {
        var commitIndex = events.IndexOf("database-commit");
        var summaryRemovalIndex = events.IndexOf(
            "cache-remove:admin-dashboard:summary");
        var transactionsRemovalIndex = events.IndexOf(
            "cache-remove:admin-dashboard:recent-transactions");

        Assert.True(commitIndex >= 0, "Database commit was not observed.");
        Assert.True(summaryRemovalIndex > commitIndex,
            "Summary cache was invalidated before database commit.");
        Assert.True(transactionsRemovalIndex > commitIndex,
            "Recent-transactions cache was invalidated before database commit.");
    }

    private static async Task<TestDatabase> CreateDatabaseAsync(
        params IInterceptor[] interceptors)
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .AddInterceptors(interceptors)
            .Options;
        var context = new ApplicationDbContext(options);
        await context.Database.EnsureCreatedAsync();
        return new TestDatabase(context, connection);
    }

    private static async Task<BankAccount> AddAccountAsync(ApplicationDbContext context, decimal balance, bool isActive = true)
    {
        var customer = new Customer
        {
            FirstName = "Test",
            LastName = "Customer",
            Email = $"customer-{Guid.NewGuid():N}@example.com"
        };
        context.Customers.Add(customer);
        await context.SaveChangesAsync();

        var account = new BankAccount
        {
            AccountNumber = Guid.NewGuid().ToString("N")[..16],
            AccountType = "Checking",
            Balance = balance,
            CustomerId = customer.Id,
            IsActive = isActive
        };
        context.BankAccounts.Add(account);
        await context.SaveChangesAsync();
        return account;
    }

    private sealed class TestDatabase(ApplicationDbContext context, SqliteConnection connection) : IAsyncDisposable
    {
        public ApplicationDbContext Context { get; } = context;

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}