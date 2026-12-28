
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
    public class CustomerService : ICustomerService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CustomerService> _logger;
        private readonly IDistributedCache? _cache;

        public CustomerService(
            ApplicationDbContext context,
            ILogger<CustomerService>? logger = null,
            IDistributedCache? cache = null)
        {
            _context = context;
            _logger = logger ?? NullLogger<CustomerService>.Instance;
            _cache = cache;
        }

        public async Task<CustomerResponseDto> CreateCustomerAsync(
            CustomerCreateDto dto)
        {
            // 1. Map DTO information into Customer model
            var customer = new Customer
            {
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                Email = dto.Email,
                Phone = dto.Phone,
                CreatedAt = DateTime.UtcNow
            };

            // 2. Add customer to database context
            _context.Customers.Add(customer);

            // 3. Save customer into SQL Server
            await _context.SaveChangesAsync();

            await AdminDashboardCache.RemoveSummaryAsync(_cache, _logger);

            _logger.LogInformation(
                LoggingEventIds.CustomerCreated,
                "Customer created with CustomerId {CustomerId}",
                customer.Id);

            // 4. Prepare response DTO
            var response = new CustomerResponseDto
            {
                Id = customer.Id,
                FirstName = customer.FirstName,
                LastName = customer.LastName,
                Email = customer.Email,
                Phone = customer.Phone,
                CreatedAt = customer.CreatedAt
            };

            // 5. Return response to controller
            return response;
        }
     
        public async Task<List<CustomerResponseDto>> GetAllCustomersAsync()
        {
            var customers = await _context.Customers.ToListAsync();
            var response = customers.Select(customer => new CustomerResponseDto
            {
                Id = customer.Id,
                FirstName = customer.FirstName,
                LastName = customer.LastName,
                Email = customer.Email,
                Phone = customer.Phone,
                CreatedAt = customer.CreatedAt

            }).ToList();

            return response;
                
        }

        public async Task<CustomerResponseDto?> GetCustomerByIdAsync(int id)
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null)
            {
                return null;
            }
            var response = new CustomerResponseDto
            {
                Id = customer.Id,
                FirstName = customer.FirstName,
                LastName = customer.LastName,
                Email = customer.Email,
                Phone = customer.Phone,
                CreatedAt = customer.CreatedAt
            };
            return response;
        }

        public async Task<CustomerResponseDto?> UpdateCustomerAsync(
            int id, CustomerUpdateDto dto)
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null)
            {
                return null;
            }
            // Update customer properties
            customer.FirstName = dto.FirstName;
            customer.LastName = dto.LastName;
            customer.Email = dto.Email;
            customer.Phone = dto.Phone;
            // Save changes to the database
            await _context.SaveChangesAsync();

            await AdminDashboardCache.RemoveSummaryAsync(_cache, _logger);

            _logger.LogInformation(
                LoggingEventIds.CustomerUpdated,
                "Customer updated with CustomerId {CustomerId}",
                customer.Id);
            var response = new CustomerResponseDto
            {
                Id = customer.Id,
                FirstName = customer.FirstName,
                LastName = customer.LastName,
                Email = customer.Email,
                Phone = customer.Phone,
                CreatedAt = customer.CreatedAt
            };
            return response;
        }

        public async Task<bool> DeleteCustomerAsync(int id)
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null)
            {
                return false;
            }
            _context.Customers.Remove(customer);
            await _context.SaveChangesAsync();

            await AdminDashboardCache.RemoveAllAsync(_cache, _logger);

            _logger.LogInformation(
                LoggingEventIds.CustomerDeleted,
                "Customer deleted with CustomerId {CustomerId}",
                id);
            return true;
        }


    }
}
