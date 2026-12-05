
namespace BankManagementAPI.DTOs
{
    public class BankTransactionResponseDto
    {
        public int Id { get; set; }

        public int AccountId { get; set; }

        public string TransactionType { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public decimal BalanceBefore { get; set; }

        public decimal BalanceAfter { get; set; }

        public string ReferenceNumber { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }
}
