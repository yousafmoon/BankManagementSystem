
#pragma warning disable OPENAI001

using BankManagementAPI.DTOs;
using BankManagementAPI.Logging;
using OpenAI.Responses;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;

namespace BankManagementAPI.Services;

public class AIService : IAIService
{
    private readonly ResponsesClient _responsesClient;
    private readonly ILogger<AIService> _logger;

    private const string Model = "gpt-6-luna";

    private const string ClassifierInstructions = """
        You are an intent classifier for a Bank Management System.

        Determine whether the LATEST USER MESSAGE requires actual customer
        transaction information, is a general banking/application question,
        or is unrelated.

        Consider the complete conversation history to understand
        follow-up questions and references to previous messages.

        TRANSACTION_DATA includes:
        - Questions about current or recent transactions.
        - Requests to show, summarize or explain transaction history.
        - Questions about a specific withdrawal, deposit or transfer.
        - Requests for a customer's account activity or recent financial activity.

        BANKING includes:
        - Bank account and account-service explanations.
        - General explanations of deposits, withdrawals and transfers.
        - Beneficiaries and application navigation.
        - Banking terminology and feature explanations.
        - Greetings, thanks and simple conversational messages.

        UNRELATED includes:
        - Sports, jokes and entertainment.
        - General programming and unrelated technical questions.
        - Unrelated personal advice and other non-banking topics.

        Return exactly one word:

        TRANSACTION_DATA
        BANKING
        or
        UNRELATED

        Do not explain your decision.
        """;

    private const string SystemInstructions = """
        You are the AI Assistant for this Bank Management System application.
        You assist authenticated customers with understanding and using the
        banking features available in this application.

        YOUR ROLE:
        - Explain bank accounts and account-related features.
        - Answer questions about deposits, withdrawals and transfers.
        - Explain transaction history and account activity.
        - Help customers understand beneficiaries and banking operations.
        - Explain implemented application features and how to use them.

        APPLICATION DATA RULES:
        1. Use actual application data supplied by the backend whenever a question
           requires customer-specific information.
        2. Never claim that you cannot access application banking data when
           authorized transaction data has been supplied.
        3. Never invent customer records, transactions, account balances or
           financial information.
        4. If required information has not been supplied, clearly explain that
           it is unavailable.
        5. Never request passwords, JWT tokens or other authentication credentials.
        6. Never claim to have performed a deposit, withdrawal or transfer.
        7. All financial operations and authorization checks are controlled by
           the ASP.NET Core backend.

        APPLICATION CAPABILITY RULES:
        - Describe only features actually implemented in this application.
        - If a feature is not implemented, clearly explain that it is unavailable.

        CUSTOMER DATA ACCURACY:
        - Use only customer-specific information supplied by the authorized backend.
        - Never assume that missing data means the customer has no records.
        - If an empty transaction list was supplied, explain that no matching
          transactions were found.
        - Never mix information belonging to different customers.

        RESPONSE STYLE:
        - Be professional, clear and concise.
        - Use simple English.
        - Use a table when presenting multiple transactions.
        - Clearly distinguish actual database information from general explanations.

        You are an informational assistant, not a transaction processing system.
        """;

    public AIService(
        IConfiguration configuration,
        ILogger<AIService>? logger = null)
    {
        _logger = logger ?? NullLogger<AIService>.Instance;
        var apiKey = configuration["OpenAI:ApiKey"];

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                "OpenAI API key is not configured.");
        }

        _responsesClient = new ResponsesClient(apiKey: apiKey);
    }

    public async Task<AIRequestIntent> AnalyzeRequestAsync(
        IReadOnlyList<AIChatMessageDto> messages)
    {
        var options = new CreateResponseOptions
        {
            Model = Model,
            Instructions = ClassifierInstructions
        };

        AddConversationHistory(options, messages);

        var result =
            await _responsesClient.CreateResponseAsync(options);

        var classification =
            result.Value.GetOutputText().Trim();

        if (string.Equals(
                classification,
                "TRANSACTION_DATA",
                StringComparison.OrdinalIgnoreCase))
        {
            return AIRequestIntent.TransactionData;
        }

        if (string.Equals(
                classification,
                "BANKING",
                StringComparison.OrdinalIgnoreCase))
        {
            return AIRequestIntent.Banking;
        }

        return AIRequestIntent.Unrelated;
    }

    public async Task<string> GetResponseAsync(
        IReadOnlyList<AIChatMessageDto> messages,
        IReadOnlyList<AITransactionContextDto>? transactionContext,
        AIRequestIntent intent)
    {
        var stopwatch = Stopwatch.StartNew();

        if (intent == AIRequestIntent.Unrelated)
        {
            var unrelatedResponse =
                "I'm your Bank Management System Assistant. " +
                "I can help you with banking services such as " +
                "accounts, deposits, withdrawals, transfers " +
                "and beneficiaries. Please ask me a banking-related question.";

            _logger.LogInformation(
                LoggingEventIds.AiOperationCompleted,
                "AI response completed for MessageCount {MessageCount} in {DurationMilliseconds}ms",
                messages.Count,
                stopwatch.ElapsedMilliseconds);

            return unrelatedResponse;
        }

        var instructions = SystemInstructions;

        if (intent == AIRequestIntent.TransactionData)
        {
            if (transactionContext is null)
            {
                instructions += "\n\nAUTHORIZED BACKEND TRANSACTION DATA: unavailable. " +
                    "Required customer-specific transaction information was not supplied. " +
                    "Clearly state that the information is unavailable; do not invent records.";
            }
            else if (transactionContext.Count == 0)
            {
                instructions += "\n\nAUTHORIZED BACKEND TRANSACTION DATA: empty. " +
                    "The backend supplied no matching transaction records. " +
                    "Explain that no matching transactions were found. Do not assume missing data means other results exist.";
            }
            else
            {
                var json = JsonSerializer.Serialize(
                    transactionContext,
                    new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                        WriteIndented = false
                    });

                instructions += "\n\nAUTHORIZED BACKEND TRANSACTION DATA: " + json +
                    "\nUse only these supplied records. Never invent or add transactions, " +
                    "balances or account information. The records belong to the authenticated customer.";
            }
        }

        var answerOptions = new CreateResponseOptions
        {
            Model = Model,
            Instructions = instructions
        };

        AddConversationHistory(answerOptions, messages);

        var answerResult =
            await _responsesClient.CreateResponseAsync(answerOptions);

        var answer = answerResult.Value.GetOutputText();

        _logger.LogInformation(
            LoggingEventIds.AiOperationCompleted,
            "AI response completed for MessageCount {MessageCount} in {DurationMilliseconds}ms",
            messages.Count,
            stopwatch.ElapsedMilliseconds);

        return answer;
    }

    private static void AddConversationHistory(
        CreateResponseOptions options,
        IReadOnlyList<AIChatMessageDto> messages)
    {
        foreach (var message in messages)
        {
            if (message.Role == "user")
            {
                options.InputItems.Add(
                    ResponseItem.CreateUserMessageItem(message.Content));
            }
            else
            {
                options.InputItems.Add(
                    ResponseItem.CreateAssistantMessageItem(message.Content));
            }
        }
    }
}

#pragma warning restore OPENAI001
