using BankManagementAPI.DTOs.Documents;

namespace BankManagementAPI.Services.Interfaces
{
    public interface IDocumentStorageService
    {
        Task<DocumentUploadResponseDto> UploadAsync(
            int customerId,
            IFormFile file);

        Task<List<DocumentUploadResponseDto>> ListAsync(
            int customerId);

        Task<Stream?> DownloadAsync(
            int customerId,
            string fileName);

        Task<bool> DeleteAsync(
            int customerId,
            string fileName);
    }
}