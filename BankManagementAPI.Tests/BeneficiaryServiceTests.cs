using BankManagementAPI.Data;
using BankManagementAPI.DTOs;
using BankManagementAPI.Models;
using BankManagementAPI.Services;
using Microsoft.EntityFrameworkCore;

namespace BankManagementAPI.Tests;

public class BeneficiaryServiceTests
{
    [Fact]
    public async Task CreateBeneficiaryAsync_CreatesBeneficiary_WhenRecipientIsValid()
    {
        await using var context = CreateContext();
        var customer = new Customer { FirstName = "Ali", LastName = "Khan", Email = "ali.beneficiary@example.com" };
        var recipient = new BankAccount { AccountNumber = "RECIPIENT001", AccountType = "Checking", CustomerId = 2, IsActive = true };
        context.Customers.Add(customer);
        context.BankAccounts.Add(recipient);
        await context.SaveChangesAsync();
        var service = new BeneficiaryService(context);

        var result = await service.CreateBeneficiaryAsync(customer.Id, new BeneficiaryCreateDto
        {
            BeneficiaryAccountId = recipient.Id,
            Nickname = "Rent account"
        });
        var savedBeneficiary = await context.Beneficiaries.SingleAsync();

        Assert.NotNull(result);
        Assert.Equal(customer.Id, result.CustomerId);
        Assert.Equal(recipient.Id, result.BeneficiaryAccountId);
        Assert.Equal("RECIPIENT001", result.AccountNumber);
        Assert.Equal("Checking", result.AccountType);
        Assert.Equal("Rent account", result.Nickname);
        Assert.True(result.IsActive);
        Assert.Equal(result.Id, savedBeneficiary.Id);
        Assert.Equal(result.CreatedAt, savedBeneficiary.CreatedAt);
    }

    [Fact]
    public async Task CreateBeneficiaryAsync_Throws_WhenCustomerDoesNotExist()
    {
        await using var context = CreateContext();
        var recipient = new BankAccount { AccountNumber = "RECIPIENT002", AccountType = "Checking", CustomerId = 2, IsActive = true };
        context.BankAccounts.Add(recipient);
        await context.SaveChangesAsync();
        var service = new BeneficiaryService(context);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.CreateBeneficiaryAsync(999, new BeneficiaryCreateDto
        {
            BeneficiaryAccountId = recipient.Id,
            Nickname = "Missing customer"
        }));

        Assert.Empty(await context.Beneficiaries.ToListAsync());
    }

    [Fact]
    public async Task CreateBeneficiaryAsync_RejectsOwnInactiveAndDuplicateAccounts()
    {
        await using var context = CreateContext();
        var customer = new Customer { FirstName = "Sara", LastName = "Ahmed", Email = "sara.beneficiary@example.com" };
        var ownAccount = new BankAccount { AccountNumber = "OWN001", AccountType = "Checking", CustomerId = 1, IsActive = true };
        var inactiveAccount = new BankAccount { AccountNumber = "INACTIVE001", AccountType = "Savings", CustomerId = 2, IsActive = false };
        var recipient = new BankAccount { AccountNumber = "RECIPIENT003", AccountType = "Checking", CustomerId = 2, IsActive = true };
        context.Customers.Add(customer);
        context.BankAccounts.AddRange(ownAccount, inactiveAccount, recipient);
        await context.SaveChangesAsync();
        var service = new BeneficiaryService(context);

        var ownException = await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateBeneficiaryAsync(customer.Id, new BeneficiaryCreateDto { BeneficiaryAccountId = ownAccount.Id, Nickname = "Own" }));
        var inactiveException = await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateBeneficiaryAsync(customer.Id, new BeneficiaryCreateDto { BeneficiaryAccountId = inactiveAccount.Id, Nickname = "Inactive" }));
        await service.CreateBeneficiaryAsync(customer.Id, new BeneficiaryCreateDto { BeneficiaryAccountId = recipient.Id, Nickname = "Recipient" });
        var duplicateException = await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateBeneficiaryAsync(customer.Id, new BeneficiaryCreateDto { BeneficiaryAccountId = recipient.Id, Nickname = "Duplicate" }));

        Assert.Equal("You cannot add your own bank account as a beneficiary.", ownException.Message);
        Assert.Equal("Cannot add an inactive bank account as beneficiary.", inactiveException.Message);
        Assert.Equal("This beneficiary has already been added.", duplicateException.Message);
        Assert.Single(await context.Beneficiaries.ToListAsync());
    }

    [Fact]
    public async Task GetAllBeneficiariesAsync_ReturnsOnlyActiveBeneficiariesForCustomer()
    {
        await using var context = CreateContext();
        var recipient = new BankAccount { AccountNumber = "RECIPIENT004", AccountType = "Checking", CustomerId = 2, IsActive = true };
        var otherRecipient = new BankAccount { AccountNumber = "RECIPIENT005", AccountType = "Savings", CustomerId = 3, IsActive = true };
        context.BankAccounts.AddRange(recipient, otherRecipient);
        await context.SaveChangesAsync();
        context.Beneficiaries.AddRange(
            new Beneficiary { CustomerId = 1, BeneficiaryAccountId = recipient.Id, Nickname = "Active", IsActive = true },
            new Beneficiary { CustomerId = 1, BeneficiaryAccountId = otherRecipient.Id, Nickname = "Inactive", IsActive = false },
            new Beneficiary { CustomerId = 2, BeneficiaryAccountId = otherRecipient.Id, Nickname = "Other customer", IsActive = true });
        await context.SaveChangesAsync();
        var service = new BeneficiaryService(context);

        var result = await service.GetAllBeneficiariesAsync(1);

        var beneficiary = Assert.Single(result);
        Assert.Equal("Active", beneficiary.Nickname);
        Assert.Equal("RECIPIENT004", beneficiary.AccountNumber);
    }

    [Fact]
    public async Task GetBeneficiaryByIdAsync_ReturnsNull_WhenCustomerDoesNotOwnBeneficiary()
    {
        await using var context = CreateContext();
        var account = new BankAccount { AccountNumber = "RECIPIENT006", AccountType = "Checking", CustomerId = 2, IsActive = true };
        var beneficiary = new Beneficiary { CustomerId = 1, BeneficiaryAccount = account, Nickname = "Owned by customer one", IsActive = true };
        context.Beneficiaries.Add(beneficiary);
        await context.SaveChangesAsync();
        var service = new BeneficiaryService(context);

        var result = await service.GetBeneficiaryByIdAsync(2, beneficiary.Id);

        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateBeneficiaryAsync_UpdatesNickname_WhenCustomerOwnsActiveBeneficiary()
    {
        await using var context = CreateContext();
        var account = new BankAccount { AccountNumber = "RECIPIENT007", AccountType = "Checking", CustomerId = 2, IsActive = true };
        var beneficiary = new Beneficiary { CustomerId = 1, BeneficiaryAccount = account, Nickname = "Old name", IsActive = true };
        context.Beneficiaries.Add(beneficiary);
        await context.SaveChangesAsync();
        var originalId = beneficiary.Id;
        var originalCreatedAt = beneficiary.CreatedAt;
        var service = new BeneficiaryService(context);

        var result = await service.UpdateBeneficiaryAsync(1, originalId, new BeneficiaryUpdateDto { Nickname = "New name" });
        var savedBeneficiary = await context.Beneficiaries.SingleAsync();

        Assert.NotNull(result);
        Assert.Equal(originalId, result.Id);
        Assert.Equal("New name", result.Nickname);
        Assert.Equal(originalCreatedAt, result.CreatedAt);
        Assert.Equal("New name", savedBeneficiary.Nickname);
    }

    [Fact]
    public async Task UpdateBeneficiaryAsync_ReturnsNull_WhenBeneficiaryIsInactive()
    {
        await using var context = CreateContext();
        var account = new BankAccount { AccountNumber = "RECIPIENT008", AccountType = "Checking", CustomerId = 2, IsActive = true };
        var beneficiary = new Beneficiary { CustomerId = 1, BeneficiaryAccount = account, Nickname = "Inactive", IsActive = false };
        context.Beneficiaries.Add(beneficiary);
        await context.SaveChangesAsync();
        var service = new BeneficiaryService(context);

        var result = await service.UpdateBeneficiaryAsync(1, beneficiary.Id, new BeneficiaryUpdateDto { Nickname = "Changed" });

        Assert.Null(result);
        Assert.Equal("Inactive", (await context.Beneficiaries.SingleAsync()).Nickname);
    }

    [Fact]
    public async Task DeactivateBeneficiaryAsync_DeactivatesOwnedBeneficiary_AndSubsequentReadsHideIt()
    {
        await using var context = CreateContext();
        var account = new BankAccount { AccountNumber = "RECIPIENT009", AccountType = "Checking", CustomerId = 2, IsActive = true };
        var beneficiary = new Beneficiary { CustomerId = 1, BeneficiaryAccount = account, Nickname = "To remove", IsActive = true };
        context.Beneficiaries.Add(beneficiary);
        await context.SaveChangesAsync();
        var service = new BeneficiaryService(context);

        var firstResult = await service.DeactivateBeneficiaryAsync(1, beneficiary.Id);
        var secondResult = await service.DeactivateBeneficiaryAsync(1, beneficiary.Id);
        var byId = await service.GetBeneficiaryByIdAsync(1, beneficiary.Id);

        Assert.True(firstResult);
        Assert.False(secondResult);
        Assert.Null(byId);
        Assert.False((await context.Beneficiaries.SingleAsync()).IsActive);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }
}