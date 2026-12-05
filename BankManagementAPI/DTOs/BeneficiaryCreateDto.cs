
using System.ComponentModel.DataAnnotations;

namespace BankManagementAPI.DTOs
{
    public class BeneficiaryCreateDto
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int BeneficiaryAccountId { get; set; }

        [Required]
        [MaxLength(50)]
        public string Nickname { get; set; } = string.Empty;
    }
}
