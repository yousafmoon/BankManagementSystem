
using BankManagementAPI.DTOs.Documents;
using BankManagementAPI.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankManagementAPI.Controllers
{
    [Authorize(Roles = "Customer")]
    [Route("api/[controller]")]
    [ApiController]
    public class DocumentsController : ControllerBase
    {
        private readonly IDocumentStorageService _documentStorageService;

        private const long MaxFileSize = 10 * 1024 * 1024; // 10 MB

        private static readonly string[] AllowedExtensions =
        {
            ".pdf",
            ".jpg",
            ".jpeg",
            ".png"
        };

        public DocumentsController(
            IDocumentStorageService documentStorageService)
        {
            _documentStorageService = documentStorageService;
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
                return Forbid();
            }

            if (file == null || file.Length == 0)
            {
                return BadRequest(new
                {
                    message = "Please select a file."
                });
            }

            if (file.Length > MaxFileSize)
            {
                return BadRequest(new
                {
                    message = "Maximum file size is 10 MB."
                });
            }

            string extension =
                Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!AllowedExtensions.Contains(extension))
            {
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
