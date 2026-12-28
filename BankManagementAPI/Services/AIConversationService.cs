
using BankManagementAPI.Data;
using BankManagementAPI.DTOs;
using BankManagementAPI.Models;
using BankManagementAPI.Logging;
using BankManagementAPI.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace BankManagementAPI.Services;

public class AIConversationService : IAIConversationService
{
    private readonly ApplicationDbContext _context;
    private readonly IAIService _aiService;
    private readonly IBankTransactionService? _transactionService;
    private readonly ILogger<AIConversationService> _logger;

    public AIConversationService(
        ApplicationDbContext context,
        IAIService aiService,
        IBankTransactionService? transactionService = null,
        ILogger<AIConversationService>? logger = null)
    {
        _context = context;
        _aiService = aiService;
        _transactionService = transactionService;
        _logger = logger ?? NullLogger<AIConversationService>.Instance;
    }

    public async Task<AIConversationDto> CreateConversationAsync(
        int customerId)
    {
        var conversation = new AIConversation
        {
            CustomerId = customerId,
            Title = "New Conversation",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.AIConversations.Add(conversation);

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            LoggingEventIds.AiOperationCompleted,
            "AI conversation created with ConversationId {ConversationId} for CustomerId {CustomerId}",
            conversation.Id,
            customerId);

        return MapConversation(conversation);
    }

    public async Task<IReadOnlyList<AIConversationDto>> GetConversationsAsync(
        int customerId)
    {
        return await _context.AIConversations
            .AsNoTracking()
            .Where(c => c.CustomerId == customerId)
            .OrderByDescending(c => c.UpdatedAt)
            .Select(c => new AIConversationDto(
                c.Id,
                c.Title,
                c.CreatedAt,
                c.UpdatedAt))
            .ToListAsync();
    }

    public async Task<AIConversationDetailDto?> GetConversationAsync(
        int customerId,
        int conversationId)
    {
        var conversation = await _context.AIConversations
            .AsNoTracking()
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c =>
                c.Id == conversationId &&
                c.CustomerId == customerId);

        if (conversation is null)
            return null;

        return new AIConversationDetailDto(
            conversation.Id,
            conversation.Title,
            conversation.CreatedAt,
            conversation.UpdatedAt,
            conversation.Messages
                .OrderBy(m => m.CreatedAt)
                .Select(m => new AIChatMessageDto(
                    m.Role,
                    m.Content))
                .ToList());
    }

    public async Task<string?> SendMessageAsync(
        int customerId,
        int conversationId,
        string content)
    {
        var conversation = await _context.AIConversations
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c =>
                c.Id == conversationId &&
                c.CustomerId == customerId);

        if (conversation is null)
            return null;

        if (string.IsNullOrWhiteSpace(content) || content.Length > 4000)
            throw new ArgumentException("Invalid message content.");

        const int maxHistoryMessages = 19;

        var messages = conversation.Messages
            .OrderBy(m => m.CreatedAt)
            .TakeLast(maxHistoryMessages)
            .Select(m => new AIChatMessageDto(m.Role, m.Content))
            .ToList();

        // Include the new message.
        // 19 previous messages + 1 new message = maximum 20.
        messages.Add(new AIChatMessageDto("user", content));

        var intent = await _aiService.AnalyzeRequestAsync(messages);

        IReadOnlyList<AITransactionContextDto>? transactionContext = null;

        if (intent == AIRequestIntent.TransactionData)
        {
            if (_transactionService is null)
            {
                throw new InvalidOperationException(
                    "Transaction service is not configured.");
            }

            var transactions =
                await _transactionService.GetTransactionsByCustomerIdAsync(
                    customerId,
                    20);

            transactionContext = transactions
                .Select(transaction => new AITransactionContextDto(
                    transaction.TransactionType,
                    transaction.Amount,
                    transaction.BalanceAfter,
                    transaction.CreatedAt))
                .ToList();
        }

        // Generate the AI response before saving either message.
        var response = await _aiService.GetResponseAsync(
            messages,
            transactionContext,
            intent);

        if (string.IsNullOrWhiteSpace(response))
        {
            throw new InvalidOperationException(
                "AI service returned an empty response.");
        }

        var now = DateTime.UtcNow;

        conversation.Messages.Add(new AIChatMessage
        {
            Role = "user",
            Content = content,
            CreatedAt = now
        });

        conversation.Messages.Add(new AIChatMessage
        {
            Role = "assistant",
            Content = response,
            CreatedAt = now.AddTicks(1)
        });

        if (conversation.Title == "New Conversation")
        {
            conversation.Title = content.Length > 150
                ? content[..150]
                : content;
        }

        conversation.UpdatedAt = now;

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            LoggingEventIds.AiOperationCompleted,
            "AI message processing completed for ConversationId {ConversationId} for CustomerId {CustomerId}",
            conversationId,
            customerId);

        return response;
    }

    private static AIConversationDto MapConversation(
        AIConversation conversation)
    {
        return new AIConversationDto(
            conversation.Id,
            conversation.Title,
            conversation.CreatedAt,
            conversation.UpdatedAt);
    }
}
