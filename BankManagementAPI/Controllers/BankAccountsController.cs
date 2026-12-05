
using BankManagementAPI.DTOs;
using BankManagementAPI.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankManagementAPI.Controllers
{
    [Authorize(Roles = "Customer")]
    [Route("api/[controller]")]
    [ApiController]
    public class BankAccountsController : ControllerBase
    {
        private readonly IBankAccountService _bankAccountService;

        public BankAccountsController(
            IBankAccountService bankAccountService)
        {
            _bankAccountService = bankAccountService;
        }

        // Get the logged-in customer's ID from JWT
        private bool TryGetCustomerId(out int customerId)
        {
            var customerIdClaim = User.FindFirst("CustomerId")?.Value;

            return int.TryParse(customerIdClaim, out customerId);
        }

        // GET: api/BankAccounts
        [HttpGet]
        public async Task<IActionResult> GetAllAccounts()
        {
            if (!TryGetCustomerId(out int customerId))
            {
                return Forbid();
            }

            var accounts = await _bankAccountService.GetAllAccountsAsync();

            var customerAccounts = accounts
                .Where(a => a.CustomerId == customerId)
                .ToList();

            return Ok(customerAccounts);
        }

        // GET: api/BankAccounts/1
        [HttpGet("{id}")]
        public async Task<IActionResult> GetAccountById(int id)
        {
            if (!TryGetCustomerId(out int customerId))
            {
                return Forbid();
            }

            var account = await _bankAccountService.GetAccountByIdAsync(id);

            if (account == null || account.CustomerId != customerId)
            {
                return NotFound("Bank account not found.");
            }

            return Ok(account);
        }

        // POST: api/BankAccounts
        [HttpPost]
        public async Task<IActionResult> CreateAccount(
            BankAccountCreateDto dto)
        {
            if (!TryGetCustomerId(out int customerId))
            {
                return Forbid();
            }

            if (dto.CustomerId != customerId)
            {
                return Forbid();
            }

            try
            {
                var account = await _bankAccountService.CreateAccountAsync(dto);

                return CreatedAtAction(
                    nameof(GetAccountById),
                    new { id = account.Id },
                    account);
            }
            catch (Exception ex)
            {
                if (ex.Message == "Customer not found.")
                {
                    return BadRequest(ex.Message);
                }

                throw;
            }
        }

        // PUT: api/BankAccounts/1
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAccount(
            int id, BankAccountUpdateDto dto)
        {
            if (!TryGetCustomerId(out int customerId))
            {
                return Forbid();
            }

            var existingAccount =
                await _bankAccountService.GetAccountByIdAsync(id);

            if (existingAccount == null ||
                existingAccount.CustomerId != customerId)
            {
                return NotFound("Bank account not found.");
            }

            var account =
                await _bankAccountService.UpdateAccountAsync(id, dto);

            if (account == null)
            {
                return NotFound("Bank account not found.");
            }

            return Ok(account);
        }

        // DELETE: api/BankAccounts/1
        [HttpDelete("{id}")]
        public async Task<IActionResult> CloseAccount(int id)
        {
            if (!TryGetCustomerId(out int customerId))
            {
                return Forbid();
            }

            var existingAccount =
                await _bankAccountService.GetAccountByIdAsync(id);

            if (existingAccount == null ||
                existingAccount.CustomerId != customerId)
            {
                return NotFound("Bank account not found.");
            }

            var result =
                await _bankAccountService.CloseAccountAsync(id);

            if (!result)
            {
                return NotFound("Bank account not found.");
            }

            return NoContent();
        }
    }
}
