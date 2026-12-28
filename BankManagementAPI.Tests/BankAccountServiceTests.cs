using BankManagementAPI.Data;
using BankManagementAPI.DTOs;
using BankManagementAPI.Models;
using BankManagementAPI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace BankManagementAPI.Tests;

public class BankAccountServiceTests
{
    [Fact]
    public async Task CreateAccountAsync_CreatesAccount_WhenCustomerExists()
    {
        await using var context = CreateContext();
        var customer = new Customer { FirstName = "Ali", LastName = "Khan", Email = "ali.account@example.com" };
        context.Customers.Add(customer);
        await context.SaveChangesAsync();
        var service = new BankAccountService(context);

        var result = await service.CreateAccountAsync(new BankAccountCreateDto { CustomerId = customer.Id, AccountType = "Checking" });
        var savedAccount = await context.BankAccounts.SingleAsync();

        Assert.NotNull(result);
        Assert.True(result.Id > 0);
        Assert.False(string.IsNullOrWhiteSpace(result.AccountNumber));
        Assert.Equal("Checking", result.AccountType);
        Assert.Equal(0m, result.Balance);
        Assert.Equal(customer.Id, result.CustomerId);
        Assert.True(result.IsActive);
        Assert.Equal(result.Id, savedAccount.Id);
        Assert.Equal(result.AccountNumber, savedAccount.AccountNumber);
        Assert.Equal(result.CreatedAt, savedAccount.CreatedAt);
    }

    [Fact]
    public async Task CreateAccountAsync_Throws_WhenCustomerDoesNotExist()
    {
        await using var context = CreateContext();
        var service = new BankAccountService(context);

        var exception = await Assert.ThrowsAsync<Exception>(() => service.CreateAccountAsync(new BankAccountCreateDto { CustomerId = 999, AccountType = "Checking" }));

        Assert.Equal("Customer not found.", exception.Message);
        Assert.Empty(await context.BankAccounts.ToListAsync());
    }

    [Fact]
    public async Task GetAllAccountsAsync_ReturnsOnlyActiveAccounts()
    {
        await using var context = CreateContext();
        context.BankAccounts.AddRange(
            new BankAccount { AccountNumber = "ACTIVE001", AccountType = "Checking", CustomerId = 1, IsActive = true },
            new BankAccount { AccountNumber = "CLOSED001", AccountType = "Savings", CustomerId = 1, IsActive = false });
        await context.SaveChangesAsync();
        var service = new BankAccountService(context);

        var result = await service.GetAllAccountsAsync();

        var account = Assert.Single(result);
        Assert.Equal("ACTIVE001", account.AccountNumber);
        Assert.True(account.IsActive);
    }

    [Fact]
    public async Task GetAccountByIdAsync_ReturnsNull_ForClosedAccount()
    {
        await using var context = CreateContext();
        var account = new BankAccount { AccountNumber = "CLOSED002", AccountType = "Savings", CustomerId = 1, IsActive = false };
        context.BankAccounts.Add(account);
        await context.SaveChangesAsync();
        var service = new BankAccountService(context);

        var result = await service.GetAccountByIdAsync(account.Id);

        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateAccountAsync_UpdatesAccountType_WhenAccountIsActive()
    {
        await using var context = CreateContext();
        var account = new BankAccount { AccountNumber = "UPDATE001", AccountType = "Checking", CustomerId = 1, Balance = 125.50m, IsActive = true };
        context.BankAccounts.Add(account);
        await context.SaveChangesAsync();
        var originalId = account.Id;
        var originalAccountNumber = account.AccountNumber;
        var originalBalance = account.Balance;
        var originalCreatedAt = account.CreatedAt;
        var service = new BankAccountService(context);

        var result = await service.UpdateAccountAsync(account.Id, new BankAccountUpdateDto { AccountType = "Savings" });
        var savedAccount = await context.BankAccounts.SingleAsync(a => a.Id == originalId);

        Assert.NotNull(result);
        Assert.Equal(originalId, result.Id);
        Assert.Equal("Savings", result.AccountType);
        Assert.Equal(originalAccountNumber, result.AccountNumber);
        Assert.Equal(originalBalance, result.Balance);
        Assert.Equal(originalCreatedAt, result.CreatedAt);
        Assert.Equal("Savings", savedAccount.AccountType);
    }

    [Fact]
    public async Task UpdateAccountAsync_ReturnsNull_ForClosedAccount()
    {
        await using var context = CreateContext();
        var account = new BankAccount { AccountNumber = "UPDATE002", AccountType = "Checking", CustomerId = 1, IsActive = false };
        context.BankAccounts.Add(account);
        await context.SaveChangesAsync();
        var service = new BankAccountService(context);

        var result = await service.UpdateAccountAsync(account.Id, new BankAccountUpdateDto { AccountType = "Savings" });

        Assert.Null(result);
        Assert.Equal("Checking", (await context.BankAccounts.SingleAsync()).AccountType);
    }

    [Fact]
    public async Task CloseAccountAsync_DeactivatesAccount_AndIsIdempotentlyRejected()
    {
        await using var context = CreateContext();
        var account = new BankAccount { AccountNumber = "CLOSE001", AccountType = "Checking", CustomerId = 1, IsActive = true };
        context.BankAccounts.Add(account);
        await context.SaveChangesAsync();
        var service = new BankAccountService(context);

        var firstResult = await service.CloseAccountAsync(account.Id);
        var secondResult = await service.CloseAccountAsync(account.Id);
        var savedAccount = await context.BankAccounts.SingleAsync();

        Assert.True(firstResult);
        Assert.False(secondResult);
        Assert.False(savedAccount.IsActive);
    }

    [Fact]
    public async Task GetAccountsByCustomerIdAsync_ReturnsOnlyActiveAccountsForCustomer()
    {
        await using var context = CreateContext();
        context.BankAccounts.AddRange(
            new BankAccount { AccountNumber = "CUSTOMER1A", AccountType = "Checking", CustomerId = 1, IsActive = true },
            new BankAccount { AccountNumber = "CUSTOMER1C", AccountType = "Savings", CustomerId = 1, IsActive = false },
            new BankAccount { AccountNumber = "CUSTOMER2A", AccountType = "Checking", CustomerId = 2, IsActive = true });
        await context.SaveChangesAsync();
        var service = new BankAccountService(context);

        var result = await service.GetAccountsByCustomerIdAsync(1);

        var account = Assert.Single(result);
        Assert.Equal("CUSTOMER1A", account.AccountNumber);
        Assert.Equal(1, account.CustomerId);
    }

    [Fact]
    public async Task UpdateAccountType_DoesNotInvalidateSummaryCache()
    {
        await using var context = CreateContext();
        var account = new BankAccount
        {
            AccountNumber = "TYPE001",
            AccountType = "Checking",
            CustomerId = 1,
            IsActive = true
        };
        context.BankAccounts.Add(account);
        await context.SaveChangesAsync();

        var cache = new TestDistributedCache();
        var service = new BankAccountService(context, cache: cache);

        await service.UpdateAccountAsync(account.Id,
            new BankAccountUpdateDto { AccountType = "Savings" });

        Assert.DoesNotContain("admin-dashboard:summary", cache.RemovedKeys);
    }

    [Fact]
    public async Task CloseAccountAsync_InvalidatesAllDashboardCachesAfterSave()
    {
        await using var context = CreateContext();
        var account = new BankAccount
        {
            AccountNumber = "CLOSECACHE001",
            AccountType = "Checking",
            CustomerId = 1,
            IsActive = true
        };
        context.BankAccounts.Add(account);
        await context.SaveChangesAsync();

        var cache = new TestDistributedCache();
        var service = new BankAccountService(context, cache: cache);

        var result = await service.CloseAccountAsync(account.Id);

        Assert.True(result);
        Assert.Contains("admin-dashboard:summary", cache.RemovedKeys);
        Assert.Contains("admin-dashboard:recent-transactions", cache.RemovedKeys);
    }

    [Fact]
    public async Task CloseAccountAsync_RedisFailureDoesNotFailSuccessfulClose()
    {
        await using var context = CreateContext();
        var account = new BankAccount
        {
            AccountNumber = "CLOSECACHE002",
            AccountType = "Checking",
            CustomerId = 1,
            IsActive = true
        };
        context.BankAccounts.Add(account);
        await context.SaveChangesAsync();

        var cache = new TestDistributedCache { ThrowOnRemove = true };
        var service = new BankAccountService(context, cache: cache);

        var result = await service.CloseAccountAsync(account.Id);

        Assert.True(result);
        Assert.False((await context.BankAccounts.SingleAsync()).IsActive);
    }

    [Fact]
    public async Task CreateAccountAsync_InvalidatesSummaryCacheAfterSave()
    {
        await using var context = CreateContext();
        var customer = new Customer
        {
            FirstName = "Account",
            LastName = "Customer",
            Email = "account.cache@example.com"
        };
        context.Customers.Add(customer);
        await context.SaveChangesAsync();

        var cache = new TestDistributedCache();
        var service = new BankAccountService(context, cache: cache);

        await service.CreateAccountAsync(new BankAccountCreateDto
        {
            CustomerId = customer.Id,
            AccountType = "Checking"
        });

        Assert.Contains("admin-dashboard:summary", cache.RemovedKeys);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }
}