
using System.ComponentModel.DataAnnotations;

namespace BankManagementAPI.DTOs
{
    public class TransferRequestDto
    {
        [Required]
        public int ReceiverAccountId { get; set; }

        [Required]
        [Range(typeof(decimal), "0.01", "999999999999.99")]
        public decimal Amount { get; set; }
    }
}
