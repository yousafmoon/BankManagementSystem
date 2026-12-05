
using BankManagementAPI.DTOs;

namespace BankManagementAPI.Services.Interfaces
{
    public interface ICustomerService
    {
        Task<CustomerResponseDto> CreateCustomerAsync(CustomerCreateDto dto);

        Task<List<CustomerResponseDto>> GetAllCustomersAsync();

        Task<CustomerResponseDto?> GetCustomerByIdAsync(int id);

        Task<CustomerResponseDto?> UpdateCustomerAsync(
            int id, CustomerUpdateDto dto);

        Task<bool> DeleteCustomerAsync(int id);
    }
}
