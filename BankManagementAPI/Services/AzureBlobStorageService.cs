
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using BankManagementAPI.DTOs.Documents;
using BankManagementAPI.Logging;
using BankManagementAPI.Services.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text;

namespace BankManagementAPI.Services
{
    public class AzureBlobStorageService : IDocumentStorageService
    {
        private readonly BlobServiceClient _blobServiceClient;
        private readonly ILogger<AzureBlobStorageService> _logger;

        private const string ContainerName = "bank-documents";

        public AzureBlobStorageService(
            BlobServiceClient blobServiceClient,
            ILogger<AzureBlobStorageService>? logger = null)
        {
            _blobServiceClient = blobServiceClient;
            _logger = logger ?? NullLogger<AzureBlobStorageService>.Instance;
        }

        // UPLOAD CUSTOMER DOCUMENT
        public async Task<DocumentUploadResponseDto> UploadAsync(
            int customerId,
            IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                throw new ArgumentException("File is empty.");
            }

            string originalFileName =
                Path.GetFileName(file.FileName);

            string extension =
                Path.GetExtension(originalFileName);

            // Generate a unique filename to avoid overwriting files.
            string storedFileName =
                $"{Guid.NewGuid()}{extension}";

            string blobName =
                $"customers/{customerId}/{storedFileName}";

            var containerClient =
                _blobServiceClient.GetBlobContainerClient(ContainerName);

            await containerClient.CreateIfNotExistsAsync();

            var blobClient =
                containerClient.GetBlobClient(blobName);

            string uploadedAt = DateTime.UtcNow.ToString("O");

            await using var stream = file.OpenReadStream();

            await blobClient.UploadAsync(
                stream,
                new BlobUploadOptions
                {
                    HttpHeaders = new BlobHttpHeaders
                    {
                        ContentType = string.IsNullOrWhiteSpace(file.ContentType)
                            ? "application/octet-stream"
                            : file.ContentType
                    },
                    Metadata = new Dictionary<string, string>
                    {
                        ["originalfilename"] = Convert.ToBase64String(
                            Encoding.UTF8.GetBytes(originalFileName)),
                        ["uploadedat"] = uploadedAt
                    }
                });

            _logger.LogInformation(
                LoggingEventIds.DocumentOperationCompleted,
                "Document upload completed for CustomerId {CustomerId} with FileSize {FileSize} and Extension {Extension}",
                customerId,
                file.Length,
                extension);

            return new DocumentUploadResponseDto
            {
                FileName = originalFileName,
                BlobName = storedFileName,
                ContentType = file.ContentType,
                FileSize = file.Length,
                UploadedAt = DateTime.Parse(uploadedAt).ToUniversalTime()
            };
        }


        // GET ALL DOCUMENTS FOR A CUSTOMER
        public async Task<List<DocumentUploadResponseDto>> ListAsync(
            int customerId)
        {
            var documents = new List<DocumentUploadResponseDto>();

            var containerClient =
                _blobServiceClient.GetBlobContainerClient(ContainerName);

            string prefix = $"customers/{customerId}/";

            // List blobs without requesting metadata in the list operation.
            await foreach (var blob in containerClient.GetBlobsAsync(
                traits: BlobTraits.None,
                states: BlobStates.None,
                prefix: prefix,
                cancellationToken: CancellationToken.None))
            {
                string storedFileName = Path.GetFileName(blob.Name);
                string originalFileName = storedFileName;

                // Retrieve metadata separately for this blob.
                var blobClient = containerClient.GetBlobClient(blob.Name);
                var properties = await blobClient.GetPropertiesAsync();

                if (properties.Value.Metadata.TryGetValue(
                    "originalfilename",
                    out var encodedName))
                {
                    originalFileName = Encoding.UTF8.GetString(
                        Convert.FromBase64String(encodedName));
                }

                documents.Add(new DocumentUploadResponseDto
                {
                    FileName = originalFileName,
                    BlobName = storedFileName,
                    ContentType = properties.Value.ContentType
                        ?? "application/octet-stream",
                    FileSize = properties.Value.ContentLength,
                    UploadedAt = properties.Value.LastModified.UtcDateTime
                });
            }

            var result = documents
                .OrderByDescending(document => document.UploadedAt)
                .ToList();

            _logger.LogInformation(
                LoggingEventIds.DocumentOperationCompleted,
                "Document listing completed for CustomerId {CustomerId} with DocumentCount {DocumentCount}",
                customerId,
                result.Count);

            return result;
        }


        // DOWNLOAD CUSTOMER DOCUMENT
        public async Task<Stream?> DownloadAsync(
            int customerId,
            string fileName)
        {
            string safeFileName = Path.GetFileName(fileName);

            if (string.IsNullOrWhiteSpace(safeFileName) ||
                safeFileName != fileName)
            {
                _logger.LogWarning(
                    LoggingEventIds.DocumentOperationFailed,
                    "Document download rejected because the file path was invalid for CustomerId {CustomerId}",
                    customerId);
                return null;
            }

            string blobName =
                $"customers/{customerId}/{safeFileName}";

            var containerClient =
                _blobServiceClient.GetBlobContainerClient(ContainerName);

            var blobClient =
                containerClient.GetBlobClient(blobName);

            if (!await blobClient.ExistsAsync())
            {
                _logger.LogWarning(
                    LoggingEventIds.DocumentOperationFailed,
                    "Document download requested for a missing document for CustomerId {CustomerId}",
                    customerId);
                return null;
            }

            var result =
                await blobClient.DownloadStreamingAsync();

            _logger.LogInformation(
                LoggingEventIds.DocumentOperationCompleted,
                "Document download completed for CustomerId {CustomerId}",
                customerId);

            return result.Value.Content;
        }

        // DELETE CUSTOMER DOCUMENT
        public async Task<bool> DeleteAsync(
            int customerId,
            string fileName)
        {
            string safeFileName = Path.GetFileName(fileName);

            if (string.IsNullOrWhiteSpace(safeFileName) ||
                safeFileName != fileName)
            {
                _logger.LogWarning(
                    LoggingEventIds.DocumentOperationFailed,
                    "Document deletion rejected because the file path was invalid for CustomerId {CustomerId}",
                    customerId);
                return false;
            }

            string blobName =
                $"customers/{customerId}/{safeFileName}";

            var containerClient =
                _blobServiceClient.GetBlobContainerClient(ContainerName);

            var blobClient =
                containerClient.GetBlobClient(blobName);

            var result = await blobClient.DeleteIfExistsAsync();

            _logger.LogInformation(
                LoggingEventIds.DocumentOperationCompleted,
                "Document deletion completed for CustomerId {CustomerId} with Deleted {Deleted}",
                customerId,
                result.Value);

            return result.Value;
        }
    }
}
