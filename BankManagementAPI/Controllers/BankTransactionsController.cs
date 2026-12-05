
using BankManagementAPI.DTOs;
using BankManagementAPI.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankManagementAPI.Controllers
{
    [Authorize(Roles = "Customer")]
    [Route("api/[controller]")]
    [ApiController]
    public class BankTransactionsController : ControllerBase
    {
        private readonly IBankTransactionService _transactionService;
        private readonly IBankAccountService _bankAccountService;

        public BankTransactionsController(
            IBankTransactionService transactionService,
            IBankAccountService bankAccountService)
        {
            _transactionService = transactionService;
            _bankAccountService = bankAccountService;
        }

        // Get logged-in customer's ID from JWT
        private bool TryGetCustomerId(out int customerId)
        {
            var customerIdClaim = User.FindFirst("CustomerId")?.Value;

            return int.TryParse(customerIdClaim, out customerId);
        }

        // Check whether the account belongs to the logged-in customer
        private async Task<bool> OwnsAccountAsync(
            int accountId,
            int customerId)
        {
            var account = await _bankAccountService
                .GetAccountByIdAsync(accountId);

            return account != null &&
                   account.CustomerId == customerId;
        }

        // DEPOSIT MONEY
        [HttpPost("deposit/{accountId}")]
        public async Task<IActionResult> Deposit(
            int accountId,
            [FromBody] DepositRequestDto dto)
        {
            if (!TryGetCustomerId(out int customerId))
            {
                return Forbid();
            }

            if (!await OwnsAccountAsync(accountId, customerId))
            {
                return NotFound("Bank account not found.");
            }

            try
            {
                var result = await _transactionService.DepositAsync(
                    accountId, dto);

                return Ok(result);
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

        // WITHDRAW MONEY
        [HttpPost("withdraw/{accountId}")]
        public async Task<IActionResult> Withdraw(
            int accountId,
            [FromBody] WithdrawalRequestDto dto)
        {
            if (!TryGetCustomerId(out int customerId))
            {
                return Forbid();
            }

            if (!await OwnsAccountAsync(accountId, customerId))
            {
                return NotFound("Bank account not found.");
            }

            try
            {
                var result = await _transactionService.WithdrawAsync(
                    accountId, dto);

                return Ok(result);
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

        // GET TRANSACTION HISTORY BY ACCOUNT ID
        [HttpGet("account/{accountId}")]
        public async Task<IActionResult> GetTransactionsByAccountId(
            int accountId)
        {
            if (!TryGetCustomerId(out int customerId))
            {
                return Forbid();
            }

            if (!await OwnsAccountAsync(accountId, customerId))
            {
                return NotFound("Bank account not found.");
            }

            try
            {
                var transactions = await _transactionService
                    .GetTransactionsByAccountIdAsync(accountId);

                return Ok(transactions);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        // TRANSFER MONEY BETWEEN ACCOUNTS
        [HttpPost("transfer/{senderAccountId}")]
        public async Task<IActionResult> Transfer(
            int senderAccountId,
            [FromBody] TransferRequestDto dto)
        {
            if (!TryGetCustomerId(out int customerId))
            {
                return Forbid();
            }

            // The sender account must belong to the logged-in customer
            if (!await OwnsAccountAsync(senderAccountId, customerId))
            {
                return NotFound("Sender bank account not found.");
            }

            try
            {
                var result = await _transactionService.TransferAsync(
                    senderAccountId, dto);

                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
