using BankManagementAPI.Data;
using BankManagementAPI.DTOs;
using BankManagementAPI.Models;
using BankManagementAPI.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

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

    private static async Task<TestDatabase> CreateDatabaseAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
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