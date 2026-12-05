
using System.ComponentModel.DataAnnotations;

namespace BankManagementAPI.DTOs
{
    public class BankAccountUpdateDto
    {
        [Required]
        [MaxLength(20)]
        public string AccountType { get; set; } = string.Empty;
    }
}
