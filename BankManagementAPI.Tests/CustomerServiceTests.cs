
using BankManagementAPI.Data;
using BankManagementAPI.DTOs;
using BankManagementAPI.Models;
using BankManagementAPI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace BankManagementAPI.Tests;

public class CustomerServiceTests
{
    [Fact]
    public async Task GetCustomerByIdAsync_ReturnsCustomer_WhenCustomerExists()
    {
        // ARRANGE: Prepare the test database and customer.

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new ApplicationDbContext(options);

        var customer = new Customer
        {
            FirstName = "Ali",
            LastName = "Khan",
            Email = "ali.test@example.com",
            Phone = "03001234567",
            CreatedAt = DateTime.UtcNow
        };

        context.Customers.Add(customer);
        await context.SaveChangesAsync();

        var service = new CustomerService(context);

        // ACT: Call the method we want to test.

        var result = await service.GetCustomerByIdAsync(customer.Id);

        // ASSERT: Check whether the returned customer is correct.

        Assert.NotNull(result);
        Assert.Equal(customer.Id, result.Id);
        Assert.Equal("Ali", result.FirstName);
        Assert.Equal("Khan", result.LastName);
        Assert.Equal("ali.test@example.com", result.Email);
    }

    [Fact]
    public async Task GetCustomerByIdAsync_ReturnsNull_WhenCustomerDoesNotExist()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new ApplicationDbContext(options);
        var service = new CustomerService(context);

        var result = await service.GetCustomerByIdAsync(999);

        Assert.Null(result);
    }

    [Fact]
    public async Task CreateCustomerAsync_CreatesCustomer_AndReturnsResponse()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new ApplicationDbContext(options);
        var service = new CustomerService(context);
        var dto = new CustomerCreateDto
        {
            FirstName = "Sara",
            LastName = "Ahmed",
            Email = "sara.test@example.com",
            Phone = "03001234567"
        };

        var result = await service.CreateCustomerAsync(dto);
        var savedCustomer = await context.Customers.SingleAsync();

        Assert.NotNull(result);
        Assert.True(result.Id > 0);
        Assert.Equal(dto.FirstName, result.FirstName);
        Assert.Equal(dto.LastName, result.LastName);
        Assert.Equal(dto.Email, result.Email);
        Assert.Equal(dto.Phone, result.Phone);
        Assert.Equal(result.Id, savedCustomer.Id);
        Assert.Equal(dto.FirstName, savedCustomer.FirstName);
        Assert.Equal(dto.LastName, savedCustomer.LastName);
        Assert.Equal(dto.Email, savedCustomer.Email);
        Assert.Equal(dto.Phone, savedCustomer.Phone);
    }

    [Fact]
    public async Task GetAllCustomersAsync_ReturnsAllCustomers()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new ApplicationDbContext(options);
        var customers = new List<Customer>
        {
            new()
            {
                FirstName = "Ali",
                LastName = "Khan",
                Email = "ali.all@example.com",
                Phone = "03001111111",
                CreatedAt = DateTime.UtcNow.AddMinutes(-3)
            },
            new()
            {
                FirstName = "Sara",
                LastName = "Ahmed",
                Email = "sara.all@example.com",
                Phone = "03002222222",
                CreatedAt = DateTime.UtcNow.AddMinutes(-2)
            },
            new()
            {
                FirstName = "Omar",
                LastName = "Malik",
                Email = "omar.all@example.com",
                Phone = "03003333333",
                CreatedAt = DateTime.UtcNow.AddMinutes(-1)
            }
        };

        context.Customers.AddRange(customers);
        await context.SaveChangesAsync();

        var service = new CustomerService(context);

        var result = await service.GetAllCustomersAsync();

        Assert.Equal(3, result.Count);

        foreach (var customer in customers)
        {
            var returnedCustomer = Assert.Single(result, c => c.Id == customer.Id);

            Assert.Equal(customer.Id, returnedCustomer.Id);
            Assert.Equal(customer.FirstName, returnedCustomer.FirstName);
            Assert.Equal(customer.LastName, returnedCustomer.LastName);
            Assert.Equal(customer.Email, returnedCustomer.Email);
            Assert.Equal(customer.Phone, returnedCustomer.Phone);
            Assert.Equal(customer.CreatedAt, returnedCustomer.CreatedAt);
        }
    }

    [Fact]
    public async Task GetAllCustomersAsync_ReturnsEmptyList_WhenNoCustomersExist()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new ApplicationDbContext(options);
        var service = new CustomerService(context);

        var result = await service.GetAllCustomersAsync();

        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task UpdateCustomerAsync_UpdatesCustomer_WhenCustomerExists()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new ApplicationDbContext(options);
        var customer = new Customer
        {
            FirstName = "Ali",
            LastName = "Khan",
            Email = "ali.original@example.com",
            Phone = "03001234567",
            CreatedAt = DateTime.UtcNow.AddDays(-1)
        };

        context.Customers.Add(customer);
        await context.SaveChangesAsync();

        var originalId = customer.Id;
        var originalCreatedAt = customer.CreatedAt;
        var service = new CustomerService(context);
        var dto = new CustomerUpdateDto
        {
            FirstName = "Sara",
            LastName = "Ahmed",
            Email = "sara.updated@example.com",
            Phone = "03009876543"
        };

        var result = await service.UpdateCustomerAsync(originalId, dto);
        var savedCustomer = await context.Customers.SingleAsync(c => c.Id == originalId);

        Assert.NotNull(result);
        Assert.Equal(originalId, result.Id);
        Assert.Equal(dto.FirstName, result.FirstName);
        Assert.Equal(dto.LastName, result.LastName);
        Assert.Equal(dto.Email, result.Email);
        Assert.Equal(dto.Phone, result.Phone);
        Assert.Equal(originalCreatedAt, result.CreatedAt);
        Assert.Equal(originalId, savedCustomer.Id);
        Assert.Equal(dto.FirstName, savedCustomer.FirstName);
        Assert.Equal(dto.LastName, savedCustomer.LastName);
        Assert.Equal(dto.Email, savedCustomer.Email);
        Assert.Equal(dto.Phone, savedCustomer.Phone);
        Assert.Equal(originalCreatedAt, savedCustomer.CreatedAt);
    }

    [Fact]
    public async Task UpdateCustomerAsync_ReturnsNull_WhenCustomerDoesNotExist()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new ApplicationDbContext(options);
        var service = new CustomerService(context);

        var result = await service.UpdateCustomerAsync(999, new CustomerUpdateDto
        {
            FirstName = "Missing",
            LastName = "Customer",
            Email = "missing.customer@example.com",
            Phone = "03000000000"
        });

        Assert.Null(result);
        Assert.Empty(await context.Customers.ToListAsync());
    }

    [Fact]
    public async Task CreateCustomerAsync_InvalidatesSummaryCacheAfterSave()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new ApplicationDbContext(options);
        var cache = new TestDistributedCache();
        await cache.SetStringAsync("admin-dashboard:summary", "summary");
        var service = new CustomerService(context, cache: cache);

        await service.CreateCustomerAsync(new CustomerCreateDto
        {
            FirstName = "Cache",
            LastName = "Test",
            Email = "cache.test@example.com"
        });

        Assert.Contains("admin-dashboard:summary", cache.RemovedKeys);
    }
}
