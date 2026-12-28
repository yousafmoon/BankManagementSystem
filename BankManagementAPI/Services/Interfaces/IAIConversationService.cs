using BankManagementAPI.DTOs;

namespace BankManagementAPI.Services.Interfaces;

public interface IAIConversationService
{
    Task<AIConversationDto> CreateConversationAsync(
        int customerId);

    Task<IReadOnlyList<AIConversationDto>> GetConversationsAsync(
        int customerId);

    Task<AIConversationDetailDto?> GetConversationAsync(
        int customerId,
        int conversationId);

    Task<string?> SendMessageAsync(
        int customerId,
        int conversationId,
        string content);
}
