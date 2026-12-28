
using BankManagementAPI.Data;
using BankManagementAPI.DTOs;
using BankManagementAPI.Models;
using BankManagementAPI.Logging;
using BankManagementAPI.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace BankManagementAPI.Services
{
    public class BeneficiaryService : IBeneficiaryService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<BeneficiaryService> _logger;

        public BeneficiaryService(
            ApplicationDbContext context,
            ILogger<BeneficiaryService>? logger = null)
        {
            _context = context;
            _logger = logger ?? NullLogger<BeneficiaryService>.Instance;
        }

        // CREATE BENEFICIARY
        public async Task<BeneficiaryResponseDto> CreateBeneficiaryAsync(
            int customerId,
            BeneficiaryCreateDto dto)
        {
            // Check whether customer exists
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == customerId);

            if (customer == null)
            {
                throw new KeyNotFoundException("Customer not found.");
            }

            // Find recipient bank account
            var account = await _context.BankAccounts
                .FirstOrDefaultAsync(a => a.Id == dto.BeneficiaryAccountId);

            if (account == null)
            {
                throw new KeyNotFoundException("Beneficiary bank account not found.");
            }

            // Recipient account must be active
            if (!account.IsActive)
            {
                throw new InvalidOperationException(
                    "Cannot add an inactive bank account as beneficiary.");
            }

            // Customer cannot add their own account
            if (account.CustomerId == customerId)
            {
                throw new InvalidOperationException(
                    "You cannot add your own bank account as a beneficiary.");
            }

            // Check duplicate beneficiary
            var duplicate = await _context.Beneficiaries
                .AnyAsync(b =>
                    b.CustomerId == customerId &&
                    b.BeneficiaryAccountId == dto.BeneficiaryAccountId);

            if (duplicate)
            {
                throw new InvalidOperationException(
                    "This beneficiary has already been added.");
            }

            var beneficiary = new Beneficiary
            {
                CustomerId = customerId,
                BeneficiaryAccountId = dto.BeneficiaryAccountId,
                Nickname = dto.Nickname,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Beneficiaries.Add(beneficiary);

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                LoggingEventIds.BeneficiaryCreated,
                "Beneficiary created with BeneficiaryId {BeneficiaryId} for CustomerId {CustomerId}",
                beneficiary.Id,
                customerId);

            return MapToResponse(beneficiary, account);
        }

        // GET ALL BENEFICIARIES
        public async Task<List<BeneficiaryResponseDto>>
            GetAllBeneficiariesAsync(int customerId)
        {
            var beneficiaries = await _context.Beneficiaries
                .AsNoTracking()
                .Include(b => b.BeneficiaryAccount)
                .Where(b =>
                    b.CustomerId == customerId &&
                    b.IsActive)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            return beneficiaries.Select(b =>
                MapToResponse(b, b.BeneficiaryAccount)).ToList();
        }

        // GET BENEFICIARY BY ID
        public async Task<BeneficiaryResponseDto?>
            GetBeneficiaryByIdAsync(int customerId, int beneficiaryId)
        {
            var beneficiary = await _context.Beneficiaries
                .AsNoTracking()
                .Include(b => b.BeneficiaryAccount)
                .FirstOrDefaultAsync(b =>
                    b.Id == beneficiaryId &&
                    b.CustomerId == customerId &&
                    b.IsActive);

            if (beneficiary == null)
            {
                return null;
            }

            return MapToResponse(
                beneficiary,
                beneficiary.BeneficiaryAccount);
        }

        // UPDATE BENEFICIARY
        public async Task<BeneficiaryResponseDto?>
            UpdateBeneficiaryAsync(
                int customerId,
                int beneficiaryId,
                BeneficiaryUpdateDto dto)
        {
            var beneficiary = await _context.Beneficiaries
                .Include(b => b.BeneficiaryAccount)
                .FirstOrDefaultAsync(b =>
                    b.Id == beneficiaryId &&
                    b.CustomerId == customerId &&
                    b.IsActive);

            if (beneficiary == null)
            {
                return null;
            }

            beneficiary.Nickname = dto.Nickname;

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                LoggingEventIds.BeneficiaryUpdated,
                "Beneficiary updated with BeneficiaryId {BeneficiaryId} for CustomerId {CustomerId}",
                beneficiary.Id,
                customerId);

            return MapToResponse(
                beneficiary,
                beneficiary.BeneficiaryAccount);
        }

        // DEACTIVATE BENEFICIARY
        public async Task<bool> DeactivateBeneficiaryAsync(
            int customerId,
            int beneficiaryId)
        {
            var beneficiary = await _context.Beneficiaries
                .FirstOrDefaultAsync(b =>
                    b.Id == beneficiaryId &&
                    b.CustomerId == customerId &&
                    b.IsActive);

            if (beneficiary == null)
            {
                return false;
            }

            beneficiary.IsActive = false;

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                LoggingEventIds.BeneficiaryDeactivated,
                "Beneficiary deactivated with BeneficiaryId {BeneficiaryId} for CustomerId {CustomerId}",
                beneficiary.Id,
                customerId);

            return true;
        }

        // MAP ENTITY TO RESPONSE DTO
        private static BeneficiaryResponseDto MapToResponse(
            Beneficiary beneficiary,
            BankAccount account)
        {
            return new BeneficiaryResponseDto
            {
                Id = beneficiary.Id,
                CustomerId = beneficiary.CustomerId,
                BeneficiaryAccountId = beneficiary.BeneficiaryAccountId,
                AccountNumber = account.AccountNumber,
                AccountType = account.AccountType,
                Nickname = beneficiary.Nickname,
                IsActive = beneficiary.IsActive,
                CreatedAt = beneficiary.CreatedAt
            };
        }
    }
}
