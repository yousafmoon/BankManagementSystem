
using BankManagementAPI.DTOs.Documents;
using BankManagementAPI.Logging;
using BankManagementAPI.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace BankManagementAPI.Controllers
{
    [Authorize(Roles = "Customer")]
    [Route("api/[controller]")]
    [ApiController]
    public class DocumentsController : ControllerBase
    {
        private readonly IDocumentStorageService _documentStorageService;
        private readonly ILogger<DocumentsController> _logger;

        private const long MaxFileSize = 10 * 1024 * 1024; // 10 MB

        private static readonly string[] AllowedExtensions =
        {
            ".pdf",
            ".jpg",
            ".jpeg",
            ".png"
        };

        public DocumentsController(
            IDocumentStorageService documentStorageService,
            ILogger<DocumentsController>? logger = null)
        {
            _documentStorageService = documentStorageService;
            _logger = logger ?? NullLogger<DocumentsController>.Instance;
        }

        // GET CUSTOMER ID FROM JWT CLAIM
        private bool TryGetCustomerId(out int customerId)
        {
            var customerIdClaim =
                User.FindFirst("CustomerId")?.Value;

            return int.TryParse(customerIdClaim, out customerId);
        }

        // POST: api/documents/upload
        [HttpPost("upload")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MaxFileSize)]
        public async Task<ActionResult<DocumentUploadResponseDto>> Upload(IFormFile file)
        {
            if (!TryGetCustomerId(out int customerId))
            {
                _logger.LogWarning(
                    LoggingEventIds.AuthorizationDenied,
                    "Document upload denied because the customer claim was unavailable");
                return Forbid();
            }

            if (file == null || file.Length == 0)
            {
                _logger.LogWarning(
                    LoggingEventIds.DocumentOperationFailed,
                    "Document upload rejected because no file content was provided");
                return BadRequest(new
                {
                    message = "Please select a file."
                });
            }

            if (file.Length > MaxFileSize)
            {
                _logger.LogWarning(
                    LoggingEventIds.DocumentOperationFailed,
                    "Document upload rejected because the file exceeded the size limit");
                return BadRequest(new
                {
                    message = "Maximum file size is 10 MB."
                });
            }

            string extension =
                Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!AllowedExtensions.Contains(extension))
            {
                _logger.LogWarning(
                    LoggingEventIds.DocumentOperationFailed,
                    "Document upload rejected because the file extension was not allowed");
                return BadRequest(new
                {
                    message = "Only PDF, JPG, JPEG and PNG files are allowed."
                });
            }

            var result =
                await _documentStorageService.UploadAsync(
                    customerId,
                    file);

            return Ok(result);
        }

        // GET: api/documents/download/{fileName}
        [HttpGet("download/{fileName}")]
        public async Task<IActionResult> Download(string fileName)
        {
            if (!TryGetCustomerId(out int customerId))
            {
                return Forbid();
            }

            var stream =
                await _documentStorageService.DownloadAsync(
                    customerId,
                    fileName);

            if (stream == null)
            {
                return NotFound(new
                {
                    message = "Document not found."
                });
            }

            return File(
                stream,
                "application/octet-stream",
                fileName);
        }

        // DELETE: api/documents/{fileName}
        [HttpDelete("{fileName}")]
        public async Task<IActionResult> Delete(string fileName)
        {
            if (!TryGetCustomerId(out int customerId))
            {
                return Forbid();
            }

            var isDeleted =
                await _documentStorageService.DeleteAsync(
                    customerId,
                    fileName);

            if (!isDeleted)
            {
                return NotFound(new
                {
                    message = "Document not found."
                });
            }

            return NoContent();
        }

        // GET ALL DOCUMENTS FOR LOGGED-IN CUSTOMER
        [HttpGet]
        public async Task<ActionResult<List<DocumentUploadResponseDto>>> GetMyDocuments()
        {
            if (!TryGetCustomerId(out int customerId))
                return Forbid();

            var documents = await _documentStorageService.ListAsync(customerId);

            return Ok(documents);
        }
    }
}
