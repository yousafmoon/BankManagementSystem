
namespace BankManagementAPI.DTOs
{
    public class BeneficiaryResponseDto
    {
        public int Id { get; set; }

        public int CustomerId { get; set; }

        public int BeneficiaryAccountId { get; set; }

        public string AccountNumber { get; set; } = string.Empty;

        public string AccountType { get; set; } = string.Empty;

        public string Nickname { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
