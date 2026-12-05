
using BankManagementAPI.DTOs;

namespace BankManagementAPI.Services.Interfaces
{
    public interface IBeneficiaryService
    {
        Task<BeneficiaryResponseDto> CreateBeneficiaryAsync(
            int customerId,
            BeneficiaryCreateDto dto);

        Task<List<BeneficiaryResponseDto>> GetAllBeneficiariesAsync(
            int customerId);

        Task<BeneficiaryResponseDto?> GetBeneficiaryByIdAsync(
            int customerId,
            int beneficiaryId);

        Task<BeneficiaryResponseDto?> UpdateBeneficiaryAsync(
            int customerId,
            int beneficiaryId,
            BeneficiaryUpdateDto dto);

        Task<bool> DeactivateBeneficiaryAsync(
            int customerId,
            int beneficiaryId);
    }
}
