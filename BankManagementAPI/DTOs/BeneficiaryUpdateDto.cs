
using System.ComponentModel.DataAnnotations;

namespace BankManagementAPI.DTOs
{
    public class BeneficiaryUpdateDto
    {
        [Required]
        [MaxLength(50)]
        public string Nickname { get; set; } = string.Empty;
    }
}
