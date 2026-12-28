
using System.ComponentModel.DataAnnotations;

namespace BankManagementAPI.DTOs;

public record SendAIMessageRequest(
    [Required]
    [StringLength(4000, MinimumLength = 1)]
    string Content);
