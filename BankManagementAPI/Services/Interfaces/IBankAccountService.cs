
using BankManagementAPI.DTOs;

namespace BankManagementAPI.Services.Interfaces
{
    public interface IBankAccountService
    {
        Task<BankAccountResponseDto> CreateAccountAsync(
            BankAccountCreateDto dto);

        Task<List<BankAccountResponseDto>> GetAllAccountsAsync();

        Task<BankAccountResponseDto?> GetAccountByIdAsync(int id);

        Task<BankAccountResponseDto?> UpdateAccountAsync(
            int id, BankAccountUpdateDto dto);


        Task<bool> CloseAccountAsync(int id);

    }
}
