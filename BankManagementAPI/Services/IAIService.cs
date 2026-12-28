
using BankManagementAPI.DTOs;

namespace BankManagementAPI.Services;

public interface IAIService
{
    Task<AIRequestIntent> AnalyzeRequestAsync(
        IReadOnlyList<AIChatMessageDto> messages);

    Task<string> GetResponseAsync(
        IReadOnlyList<AIChatMessageDto> messages,
        IReadOnlyList<AITransactionContextDto>? transactionContext,
        AIRequestIntent intent);
}
