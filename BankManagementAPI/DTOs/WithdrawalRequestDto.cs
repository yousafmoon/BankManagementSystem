
using System.ComponentModel.DataAnnotations;

namespace BankManagementAPI.DTOs
{
    public class WithdrawalRequestDto
    {
        [Required]
        [Range(typeof(decimal), "0.01", "999999999999.99")]
        public decimal Amount { get; set; }
    }
}
