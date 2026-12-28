
using BankManagementAPI.DTOs;
using System.ComponentModel.DataAnnotations;

namespace BankManagementAPI.Models;

public class AIConversation
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = "New Conversation";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<AIChatMessage> Messages { get; set; }
        = new List<AIChatMessage>();
}
