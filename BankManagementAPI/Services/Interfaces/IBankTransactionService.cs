
using BankManagementAPI.DTOs;

namespace BankManagementAPI.Services.Interfaces
{
    public interface IBankTransactionService
    {
        // Deposit money
        Task<BankTransactionResponseDto?> DepositAsync(
            int accountId,
            DepositRequestDto dto);

        // Withdraw money
        Task<BankTransactionResponseDto?> WithdrawAsync(
            int accountId,
            WithdrawalRequestDto dto);

        // Get transaction history
        Task<List<BankTransactionResponseDto>> GetTransactionsByAccountIdAsync(
            int accountId);

        // Get recent transaction history for one authenticated customer
        Task<List<BankTransactionResponseDto>>
            GetTransactionsByCustomerIdAsync(
                int customerId,
                int limit = 20);

        // Transfer money between two accounts
        Task<List<BankTransactionResponseDto>> TransferAsync(
     int senderAccountId,
     TransferRequestDto dto);
    }
}
