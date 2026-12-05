
using System.ComponentModel.DataAnnotations;

namespace BankManagementAPI.DTOs
{
    public class BankAccountCreateDto
    {
        [Required]
        public int CustomerId { get; set; }

        [Required]
        [MaxLength(20)]
        public string AccountType { get; set; } = string.Empty;
    }
}
