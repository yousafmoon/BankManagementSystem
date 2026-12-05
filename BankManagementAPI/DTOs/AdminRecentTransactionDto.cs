namespace BankManagementAPI.DTOs
{
    public class AdminRecentTransactionDto
    {
        public int TransactionId { get; set; }

        public string? AccountNumber { get; set; }

        public string TransactionType { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public DateTime TransactionDate { get; set; }
    }
}
