
namespace BankManagementAPI.DTOs;

public record AIConversationDetailDto(
    int Id,
    string Title,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    List<AIChatMessageDto> Messages);
