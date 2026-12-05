using BankManagementAPI.Data;
using BankManagementAPI.Models;
using BankManagementAPI.Services;
using Microsoft.EntityFrameworkCore;

namespace BankManagementAPI.Tests;

public class AdminDashboardServiceTests
{
    [Fact]
    public async Task GetSummaryAsync_ReturnsTotalCustomerCount()
    {
        await using var context = CreateContext();
        context.Customers.AddRange(
            CreateCustomer("one@example.com"),
            CreateCustomer("two@example.com"),
            CreateCustomer("three@example.com"));
        await context.SaveChangesAsync();
        var service = new AdminDashboardService(context);

        var result = await service.GetSummaryAsync();

        Assert.Equal(3, result.TotalCustomers);
    }

    [Fact]
    public async Task GetSummaryAsync_CountsOnlyActiveBankAccounts()
    {
        await using var context = CreateContext();
        context.BankAccounts.AddRange(
            CreateAccount("ACTIVE001", true),
            CreateAccount("ACTIVE002", true),
            CreateAccount("CLOSED001", false));
        await context.SaveChangesAsync();
        var service = new AdminDashboardService(context);

        var result = await service.GetSummaryAsync();

        Assert.Equal(2, result.TotalBankAccounts);
    }

    [Fact]
    public async Task GetSummaryAsync_SumsDepositsAndWithdrawals()
    {
        await using var context = CreateContext();
        var account = CreateAccount("ACCOUNT001", true);
        context.BankAccounts.Add(account);
        context.BankTransactions.AddRange(
            CreateTransaction(account, "Deposit", 100m),
            CreateTransaction(account, "Deposit", 25m),
            CreateTransaction(account, "Withdrawal", 40m));
        await context.SaveChangesAsync();
        var service = new AdminDashboardService(context);

        var result = await service.GetSummaryAsync();

        Assert.Equal(125m, result.TotalDeposits);
        Assert.Equal(40m, result.TotalWithdrawals);
    }

    [Fact]
    public async Task GetSummaryAsync_ExcludesTransferTransactionsFromTotals()
    {
        await using var context = CreateContext();
        var account = CreateAccount("ACCOUNT002", true);
        context.BankAccounts.Add(account);
        context.BankTransactions.AddRange(
            CreateTransaction(account, "TransferOut", 500m),
            CreateTransaction(account, "TransferIn", 500m));
        await context.SaveChangesAsync();
        var service = new AdminDashboardService(context);

        var result = await service.GetSummaryAsync();

        Assert.Equal(0m, result.TotalDeposits);
        Assert.Equal(0m, result.TotalWithdrawals);
    }

    [Fact]
    public async Task GetRecentTransactionsAsync_ReturnsAtMostTenNewestTransactions()
    {
        await using var context = CreateContext();
        var account = CreateAccount("ACCOUNT003", true);
        context.BankAccounts.Add(account);
        var firstTransactionDate = DateTime.UtcNow.AddMinutes(-12);

        for (var index = 0; index < 12; index++)
        {
            context.BankTransactions.Add(CreateTransaction(
                account,
                "Deposit",
                index + 1,
                firstTransactionDate.AddMinutes(index)));
        }

        await context.SaveChangesAsync();
        var service = new AdminDashboardService(context);

        var result = await service.GetRecentTransactionsAsync();

        Assert.Equal(10, result.Count);
        Assert.Equal(12m, result[0].Amount);
        Assert.Equal(3m, result[^1].Amount);
        Assert.DoesNotContain(result, transaction => transaction.Amount == 1m);
        Assert.Equal("ACCOUNT003", result[0].AccountNumber);
    }

    [Fact]
    public async Task GetRecentTransactionsAsync_OrdersTransactionsNewestFirst()
    {
        await using var context = CreateContext();
        var account = CreateAccount("ACCOUNT004", true);
        context.BankAccounts.Add(account);
        var firstTransactionDate = DateTime.UtcNow.AddMinutes(-3);

        context.BankTransactions.AddRange(
            CreateTransaction(account, "Deposit", 10m, firstTransactionDate),
            CreateTransaction(account, "Withdrawal", 20m, firstTransactionDate.AddMinutes(2)),
            CreateTransaction(account, "Deposit", 30m, firstTransactionDate.AddMinutes(1)));
        await context.SaveChangesAsync();
        var service = new AdminDashboardService(context);

        var result = await service.GetRecentTransactionsAsync();

        Assert.Equal(20m, result[0].Amount);
        Assert.Equal(30m, result[1].Amount);
        Assert.Equal(10m, result[2].Amount);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    private static Customer CreateCustomer(string email)
    {
        return new Customer
        {
            FirstName = "Test",
            LastName = "Customer",
            Email = email
        };
    }

    private static BankAccount CreateAccount(
        string accountNumber,
        bool isActive)
    {
        return new BankAccount
        {
            AccountNumber = accountNumber,
            AccountType = "Checking",
            CustomerId = 1,
            IsActive = isActive
        };
    }

    private static BankTransaction CreateTransaction(
        BankAccount account,
        string transactionType,
        decimal amount,
        DateTime? createdAt = null)
    {
        return new BankTransaction
        {
            BankAccount = account,
            AccountId = account.Id,
            TransactionType = transactionType,
            Amount = amount,
            CreatedAt = createdAt ?? DateTime.UtcNow,
            ReferenceNumber = Guid.NewGuid().ToString("N")
        };
    }
}
