
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace BankManagementAPI.Models
{
    public class BankTransaction
    {
        public int Id { get; set; }

        public int AccountId { get; set; }

        [Required]
        public BankAccount BankAccount { get; set; } = null!;

        [Required]
        [MaxLength(20)]
        public string TransactionType { get; set; } = string.Empty;

        [Precision(18, 2)]
        public decimal Amount { get; set; }

        [Precision(18, 2)]
        public decimal BalanceBefore { get; set; }

        [Precision(18, 2)]
        public decimal BalanceAfter { get; set; }

        [Required]
        [MaxLength(50)]
        public string ReferenceNumber { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
