
using System.ComponentModel.DataAnnotations;

namespace BankManagementAPI.Models;

public class AIChatMessage
{
    public int Id { get; set; }

    public int ConversationId { get; set; }

    [Required]
    [MaxLength(20)]
    public string Role { get; set; } = string.Empty;

    [Required]
    [MaxLength(4000)]
    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public AIConversation Conversation { get; set; } = null!;
}
