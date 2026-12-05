
using BankManagementAPI.DTOs;
using BankManagementAPI.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankManagementAPI.Controllers
{
    [Authorize(Roles = "Customer")]
    [ApiController]
    [Route("api/[controller]")]
    public class BeneficiariesController : ControllerBase
    {
        private readonly IBeneficiaryService _beneficiaryService;

        public BeneficiariesController(
            IBeneficiaryService beneficiaryService)
        {
            _beneficiaryService = beneficiaryService;
        }

        // Get logged-in customer's ID from JWT
        private bool TryGetCustomerId(out int customerId)
        {
            var customerIdClaim = User.FindFirst("CustomerId")?.Value;

            return int.TryParse(customerIdClaim, out customerId);
        }

        // CREATE BENEFICIARY
        [HttpPost("{customerId}")]
        public async Task<IActionResult> CreateBeneficiary(
            int customerId,
            [FromBody] BeneficiaryCreateDto dto)
        {
            if (!TryGetCustomerId(out int loggedInCustomerId))
            {
                return Forbid();
            }

            if (customerId != loggedInCustomerId)
            {
                return NotFound(new
                {
                    message = "Beneficiary not found."
                });
            }

            try
            {
                var result = await _beneficiaryService
                    .CreateBeneficiaryAsync(loggedInCustomerId, dto);

                return CreatedAtAction(
                    nameof(GetBeneficiaryById),
                    new
                    {
                        customerId = loggedInCustomerId,
                        beneficiaryId = result.Id
                    },
                    result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // GET ALL BENEFICIARIES
        [HttpGet("{customerId}")]
        public async Task<IActionResult> GetAllBeneficiaries(
            int customerId)
        {
            if (!TryGetCustomerId(out int loggedInCustomerId))
            {
                return Forbid();
            }

            if (customerId != loggedInCustomerId)
            {
                return NotFound(new
                {
                    message = "Beneficiary not found."
                });
            }

            var result = await _beneficiaryService
                .GetAllBeneficiariesAsync(loggedInCustomerId);

            return Ok(result);
        }

        // GET BENEFICIARY BY ID
        [HttpGet("{customerId}/{beneficiaryId}")]
        public async Task<IActionResult> GetBeneficiaryById(
            int customerId,
            int beneficiaryId)
        {
            if (!TryGetCustomerId(out int loggedInCustomerId))
            {
                return Forbid();
            }

            if (customerId != loggedInCustomerId)
            {
                return NotFound(new
                {
                    message = "Beneficiary not found."
                });
            }

            var result = await _beneficiaryService
                .GetBeneficiaryByIdAsync(
                    loggedInCustomerId,
                    beneficiaryId);

            if (result == null)
            {
                return NotFound(new
                {
                    message = "Beneficiary not found."
                });
            }

            return Ok(result);
        }

        // UPDATE BENEFICIARY
        [HttpPut("{customerId}/{beneficiaryId}")]
        public async Task<IActionResult> UpdateBeneficiary(
            int customerId,
            int beneficiaryId,
            [FromBody] BeneficiaryUpdateDto dto)
        {
            if (!TryGetCustomerId(out int loggedInCustomerId))
            {
                return Forbid();
            }

            if (customerId != loggedInCustomerId)
            {
                return NotFound(new
                {
                    message = "Beneficiary not found."
                });
            }

            var result = await _beneficiaryService
                .UpdateBeneficiaryAsync(
                    loggedInCustomerId,
                    beneficiaryId,
                    dto);

            if (result == null)
            {
                return NotFound(new
                {
                    message = "Beneficiary not found."
                });
            }

            return Ok(result);
        }

        // DEACTIVATE BENEFICIARY
        [HttpDelete("{customerId}/{beneficiaryId}")]
        public async Task<IActionResult> DeactivateBeneficiary(
            int customerId,
            int beneficiaryId)
        {
            if (!TryGetCustomerId(out int loggedInCustomerId))
            {
                return Forbid();
            }

            if (customerId != loggedInCustomerId)
            {
                return NotFound(new
                {
                    message = "Beneficiary not found."
                });
            }

            var result = await _beneficiaryService
                .DeactivateBeneficiaryAsync(
                    loggedInCustomerId,
                    beneficiaryId);

            if (!result)
            {
                return NotFound(new
                {
                    message = "Beneficiary not found."
                });
            }

            return NoContent();
        }
    }
}
