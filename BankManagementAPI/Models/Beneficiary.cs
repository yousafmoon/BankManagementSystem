
using System.ComponentModel.DataAnnotations;

namespace BankManagementAPI.Models
{
    public class Beneficiary
    {
        public int Id { get; set; }

        // Customer who saved this beneficiary
        public int CustomerId { get; set; }

        public Customer Customer { get; set; } = null!;

        // Bank account belonging to the recipient
        public int BeneficiaryAccountId { get; set; }

        public BankAccount BeneficiaryAccount { get; set; } = null!;

        [Required]
        [MaxLength(50)]
        public string Nickname { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
