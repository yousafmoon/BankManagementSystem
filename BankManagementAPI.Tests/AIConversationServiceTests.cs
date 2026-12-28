
using BankManagementAPI.Data;
using BankManagementAPI.DTOs;
using BankManagementAPI.Models;
using BankManagementAPI.Services;
using BankManagementAPI.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BankManagementAPI.Tests;

public class AIConversationServiceTests
{
    [Fact]
    public async Task CreateConversationAsync_CreatesConversationForCustomer()
    {
        await using var context = CreateContext();

        context.Customers.Add(CreateCustomer("one@example.com"));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        var result = await service.CreateConversationAsync(1);

        Assert.True(result.Id > 0);
        Assert.Equal("New Conversation", result.Title);

        var savedConversation = await context.AIConversations
            .FirstOrDefaultAsync(c => c.Id == result.Id);

        Assert.NotNull(savedConversation);
        Assert.Equal(1, savedConversation.CustomerId);
    }

    [Fact]
    public async Task GetConversationsAsync_ReturnsOnlyCustomersOwnConversations()
    {
        await using var context = CreateContext();

        context.Customers.AddRange(
            CreateCustomer("one@example.com"),
            CreateCustomer("two@example.com"));

        await context.SaveChangesAsync();

        context.AIConversations.AddRange(
            CreateConversation(1, "Customer One Conversation"),
            CreateConversation(2, "Customer Two Conversation"));

        await context.SaveChangesAsync();

        var service = CreateService(context);

        var result = await service.GetConversationsAsync(1);

        Assert.Single(result);
        Assert.Equal("Customer One Conversation", result[0].Title);
    }

    [Fact]
    public async Task GetConversationAsync_ReturnsConversationWithMessages()
    {
        await using var context = CreateContext();

        context.Customers.Add(CreateCustomer("one@example.com"));
        await context.SaveChangesAsync();

        var conversation = CreateConversation(1, "Banking Question");

        conversation.Messages.Add(new AIChatMessage
        {
            Role = "user",
            Content = "How can I check my balance?",
            CreatedAt = DateTime.UtcNow
        });

        conversation.Messages.Add(new AIChatMessage
        {
            Role = "assistant",
            Content = "You can check your balance from your dashboard.",
            CreatedAt = DateTime.UtcNow.AddTicks(1)
        });

        context.AIConversations.Add(conversation);
        await context.SaveChangesAsync();

        var service = CreateService(context);

        var result = await service.GetConversationAsync(
            1,
            conversation.Id);

        Assert.NotNull(result);
        Assert.Equal("Banking Question", result.Title);
        Assert.Equal(2, result.Messages.Count);
        Assert.Equal("user", result.Messages[0].Role);
        Assert.Equal("assistant", result.Messages[1].Role);
    }

    [Fact]
    public async Task GetConversationAsync_ReturnsNullForAnotherCustomersConversation()
    {
        await using var context = CreateContext();

        context.Customers.AddRange(
            CreateCustomer("one@example.com"),
            CreateCustomer("two@example.com"));

        await context.SaveChangesAsync();

        var conversation = CreateConversation(2, "Private Conversation");

        context.AIConversations.Add(conversation);
        await context.SaveChangesAsync();

        var service = CreateService(context);

        var result = await service.GetConversationAsync(
            1,
            conversation.Id);

        Assert.Null(result);
    }

    [Fact]
    public async Task SendMessageAsync_SavesUserAndAssistantMessages()
    {
        await using var context = CreateContext();

        context.Customers.Add(CreateCustomer("one@example.com"));
        await context.SaveChangesAsync();

        var conversation = CreateConversation(1, "New Conversation");

        context.AIConversations.Add(conversation);
        await context.SaveChangesAsync();

        var fakeAIService = new FakeAIService(
            "Your account balance is available in your dashboard.");

        var service = new AIConversationService(
            context,
            fakeAIService);

        var result = await service.SendMessageAsync(
            1,
            conversation.Id,
            "How can I check my balance?");

        Assert.Equal(
            "Your account balance is available in your dashboard.",
            result);

        var savedMessages = await context.AIChatMessages
            .Where(m => m.ConversationId == conversation.Id)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync();

        Assert.Equal(2, savedMessages.Count);

        Assert.Equal("user", savedMessages[0].Role);
        Assert.Equal(
            "How can I check my balance?",
            savedMessages[0].Content);

        Assert.Equal("assistant", savedMessages[1].Role);
        Assert.Equal(
            "Your account balance is available in your dashboard.",
            savedMessages[1].Content);

        Assert.Equal(
            "How can I check my balance?",
            conversation.Title);
    }

    [Fact]
    public async Task SendMessageAsync_GeneralQuestionDoesNotRetrieveTransactions()
    {
        await using var context = CreateContext();

        context.Customers.Add(CreateCustomer("one@example.com"));
        await context.SaveChangesAsync();

        var conversation = CreateConversation(1, "General Question");
        context.AIConversations.Add(conversation);
        await context.SaveChangesAsync();

        var fakeAIService = new FakeAIService(
            "A transfer moves money between bank accounts.",
            intent: AIRequestIntent.Banking);
        var fakeTransactionService = new FakeBankTransactionService();

        var service = new AIConversationService(
            context,
            fakeAIService,
            fakeTransactionService);

        await service.SendMessageAsync(
            1,
            conversation.Id,
            "What is a bank transfer?");

        Assert.False(fakeTransactionService.WasCalled);
        Assert.Null(fakeAIService.ReceivedTransactionContext);
        Assert.Equal(AIRequestIntent.Banking, fakeAIService.ReceivedIntent);
    }

    [Fact]
    public async Task SendMessageAsync_TransactionQuestionSuppliesOnlyOwnLatest20Transactions()
    {
        await using var context = CreateContext();

        var customerOne = CreateCustomer("one@example.com");
        var customerTwo = CreateCustomer("two@example.com");
        context.Customers.AddRange(customerOne, customerTwo);
        await context.SaveChangesAsync();

        var accountOne = new BankAccount
        {
            AccountNumber = "CUSTOMER1",
            AccountType = "Checking",
            Balance = 1000m,
            CustomerId = customerOne.Id,
            IsActive = true
        };
        var accountTwo = new BankAccount
        {
            AccountNumber = "CUSTOMER2",
            AccountType = "Checking",
            Balance = 2000m,
            CustomerId = customerTwo.Id,
            IsActive = true
        };
        context.BankAccounts.AddRange(accountOne, accountTwo);
        await context.SaveChangesAsync();

        for (var index = 1; index <= 25; index++)
        {
            context.BankTransactions.Add(new BankTransaction
            {
                AccountId = accountOne.Id,
                TransactionType = "Deposit",
                Amount = index,
                BalanceBefore = 1000m,
                BalanceAfter = 1000m + index,
                ReferenceNumber = $"ONE-{index}",
                CreatedAt = DateTime.UtcNow.AddMinutes(index)
            });
        }

        context.BankTransactions.Add(new BankTransaction
        {
            AccountId = accountTwo.Id,
            TransactionType = "Withdrawal",
            Amount = 999m,
            BalanceBefore = 2000m,
            BalanceAfter = 1001m,
            ReferenceNumber = "TWO-PRIVATE",
            CreatedAt = DateTime.UtcNow.AddMinutes(100)
        });
        await context.SaveChangesAsync();

        var conversation = CreateConversation(customerOne.Id, "Transaction Question");
        context.AIConversations.Add(conversation);
        await context.SaveChangesAsync();

        var fakeAIService = new FakeAIService(
            "Here are your latest transactions.",
            intent: AIRequestIntent.TransactionData);
        var transactionService = new BankTransactionService(context);

        var service = new AIConversationService(
            context,
            fakeAIService,
            transactionService);

        await service.SendMessageAsync(
            customerOne.Id,
            conversation.Id,
            "Show my current transactions");

        Assert.NotNull(fakeAIService.ReceivedTransactionContext);
        Assert.Equal(20, fakeAIService.ReceivedTransactionContext.Count);
        Assert.DoesNotContain(
            fakeAIService.ReceivedTransactionContext,
            transaction => transaction.TransactionType == "Withdrawal" &&
                           transaction.Amount == 999m);
        Assert.All(
            fakeAIService.ReceivedTransactionContext,
            transaction => Assert.Equal("Deposit", transaction.TransactionType));
    }

    [Fact]
    public async Task SendMessageAsync_EmptyTransactionResultSuppliesEmptyContext()
    {
        await using var context = CreateContext();

        context.Customers.Add(CreateCustomer("one@example.com"));
        await context.SaveChangesAsync();

        var conversation = CreateConversation(1, "Transaction Question");
        context.AIConversations.Add(conversation);
        await context.SaveChangesAsync();

        var fakeAIService = new FakeAIService(
            "No matching transactions were found.",
            intent: AIRequestIntent.TransactionData);
        var fakeTransactionService = new FakeBankTransactionService();

        var service = new AIConversationService(
            context,
            fakeAIService,
            fakeTransactionService);

        await service.SendMessageAsync(
            1,
            conversation.Id,
            "Show my current transactions");

        Assert.True(fakeTransactionService.WasCalled);
        Assert.Equal(1, fakeTransactionService.ReceivedCustomerId);
        Assert.Equal(20, fakeTransactionService.ReceivedLimit);
        Assert.NotNull(fakeAIService.ReceivedTransactionContext);
        Assert.Empty(fakeAIService.ReceivedTransactionContext);
    }

    [Fact]
    public async Task SendMessageAsync_ReturnsNullForAnotherCustomersConversation()
    {
        await using var context = CreateContext();

        context.Customers.AddRange(
            CreateCustomer("one@example.com"),
            CreateCustomer("two@example.com"));

        await context.SaveChangesAsync();

        var conversation = CreateConversation(2, "Private Conversation");

        context.AIConversations.Add(conversation);
        await context.SaveChangesAsync();

        var fakeAIService = new FakeAIService("Fake response.");

        var service = new AIConversationService(
            context,
            fakeAIService);

        var result = await service.SendMessageAsync(
            1,
            conversation.Id,
            "Can I access this conversation?");

        Assert.Null(result);
        Assert.False(fakeAIService.WasCalled);

        Assert.Empty(await context.AIChatMessages.ToListAsync());
    }

    [Fact]
    public async Task SendMessageAsync_RejectsEmptyMessage()
    {
        await using var context = CreateContext();

        context.Customers.Add(CreateCustomer("one@example.com"));
        await context.SaveChangesAsync();

        var conversation = CreateConversation(1, "New Conversation");

        context.AIConversations.Add(conversation);
        await context.SaveChangesAsync();

        var fakeAIService = new FakeAIService("Fake response.");

        var service = new AIConversationService(
            context,
            fakeAIService);

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.SendMessageAsync(
                1,
                conversation.Id,
                "   "));

        Assert.False(fakeAIService.WasCalled);
    }

    [Fact]
    public async Task SendMessageAsync_SendsOnlyLatest20MessagesToAI()
    {
        await using var context = CreateContext();

        context.Customers.Add(CreateCustomer("one@example.com"));
        await context.SaveChangesAsync();

        var conversation = CreateConversation(1, "Long Conversation");

        // Add 25 historical messages.
        for (var index = 1; index <= 25; index++)
        {
            conversation.Messages.Add(new AIChatMessage
            {
                Role = index % 2 == 0 ? "assistant" : "user",
                Content = $"Historical message {index}",
                CreatedAt = DateTime.UtcNow.AddMinutes(index)
            });
        }

        context.AIConversations.Add(conversation);
        await context.SaveChangesAsync();

        var fakeAIService = new FakeAIService("Fake response.");

        var service = new AIConversationService(
            context,
            fakeAIService);

        await service.SendMessageAsync(
            1,
            conversation.Id,
            "Current message");

        // AI should receive exactly 20 messages.
        Assert.NotNull(fakeAIService.ReceivedMessages);
        Assert.Equal(20, fakeAIService.ReceivedMessages.Count);

        // First message should be historical message 7.
        Assert.Equal(
            "Historical message 7",
            fakeAIService.ReceivedMessages[0].Content);

        // Last message should be the new user message.
        Assert.Equal(
            "Current message",
            fakeAIService.ReceivedMessages[19].Content);

        // All 25 old messages and 2 new messages remain saved.
        var savedMessages = await context.AIChatMessages
            .Where(m => m.ConversationId == conversation.Id)
            .ToListAsync();

        Assert.Equal(27, savedMessages.Count);
    }

    [Fact]
    public async Task SendMessageAsync_DoesNotSaveMessagesWhenAIServiceFails()
    {
        await using var context = CreateContext();

        context.Customers.Add(CreateCustomer("one@example.com"));
        await context.SaveChangesAsync();

        var conversation = CreateConversation(1, "New Conversation");

        context.AIConversations.Add(conversation);
        await context.SaveChangesAsync();

        var fakeAIService = new FakeAIService(
            "Fake response.",
            shouldFail: true);

        var service = new AIConversationService(
            context,
            fakeAIService);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SendMessageAsync(
                1,
                conversation.Id,
                "How can I check my balance?"));

        Assert.True(fakeAIService.WasCalled);

        var savedMessages = await context.AIChatMessages
            .Where(m => m.ConversationId == conversation.Id)
            .ToListAsync();

        Assert.Empty(savedMessages);

        var savedConversation = await context.AIConversations
            .FirstAsync(c => c.Id == conversation.Id);

        Assert.Equal("New Conversation", savedConversation.Title);
    }


    [Fact]
    public async Task SendMessageAsync_DoesNotSaveMessagesWhenAIResponseIsEmpty()
    {
        await using var context = CreateContext();

        context.Customers.Add(CreateCustomer("one@example.com"));
        await context.SaveChangesAsync();

        var conversation = CreateConversation(1, "New Conversation");

        context.AIConversations.Add(conversation);
        await context.SaveChangesAsync();

        var fakeAIService = new FakeAIService("   ");

        var service = new AIConversationService(
            context,
            fakeAIService);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SendMessageAsync(
                1,
                conversation.Id,
                "How can I check my balance?"));

        var savedMessages = await context.AIChatMessages
            .Where(m => m.ConversationId == conversation.Id)
            .ToListAsync();

        Assert.Empty(savedMessages);
    }

    [Fact]
    public async Task SendMessageAsync_DoesNotSaveMessagesWhenAIResponseIsNull()
    {
        await using var context = CreateContext();

        context.Customers.Add(CreateCustomer("one@example.com"));
        await context.SaveChangesAsync();

        var conversation = CreateConversation(1, "New Conversation");

        context.AIConversations.Add(conversation);
        await context.SaveChangesAsync();

        var fakeAIService = new FakeAIService(null!);

        var service = new AIConversationService(
            context,
            fakeAIService);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SendMessageAsync(
                1,
                conversation.Id,
                "How can I check my balance?"));

        var savedMessages = await context.AIChatMessages
            .Where(m => m.ConversationId == conversation.Id)
            .ToListAsync();

        Assert.Empty(savedMessages);
    }


    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    private static AIConversationService CreateService(
        ApplicationDbContext context)
    {
        return new AIConversationService(
            context,
            new FakeAIService("Test AI response."));
    }

    private static Customer CreateCustomer(string email)
    {
        return new Customer
        {
            FirstName = "Test",
            LastName = "Customer",
            Email = email
        };
    }

    private static AIConversation CreateConversation(
        int customerId,
        string title)
    {
        return new AIConversation
        {
            CustomerId = customerId,
            Title = title,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    private sealed class FakeBankTransactionService : IBankTransactionService
    {
        public bool WasCalled { get; private set; }

        public int? ReceivedCustomerId { get; private set; }

        public int? ReceivedLimit { get; private set; }

        public Task<BankTransactionResponseDto?> DepositAsync(
            int accountId,
            DepositRequestDto dto)
        {
            throw new NotSupportedException();
        }

        public Task<BankTransactionResponseDto?> WithdrawAsync(
            int accountId,
            WithdrawalRequestDto dto)
        {
            throw new NotSupportedException();
        }

        public Task<List<BankTransactionResponseDto>>
            GetTransactionsByAccountIdAsync(int accountId)
        {
            throw new NotSupportedException();
        }

        public Task<List<BankTransactionResponseDto>>
            GetTransactionsByCustomerIdAsync(
                int customerId,
                int limit = 20)
        {
            WasCalled = true;
            ReceivedCustomerId = customerId;
            ReceivedLimit = limit;
            return Task.FromResult(new List<BankTransactionResponseDto>());
        }

        public Task<List<BankTransactionResponseDto>> TransferAsync(
            int senderAccountId,
            TransferRequestDto dto)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class FakeAIService : IAIService
    {
        private readonly string _response;
        private readonly bool _shouldFail;
        private readonly AIRequestIntent _intent;

        public bool WasCalled { get; private set; }

        public IReadOnlyList<AIChatMessageDto>? ReceivedMessages { get; private set; }

        public IReadOnlyList<AITransactionContextDto>? ReceivedTransactionContext { get; private set; }

        public AIRequestIntent ReceivedIntent { get; private set; }

        public FakeAIService(
            string response,
            bool shouldFail = false,
            AIRequestIntent intent = AIRequestIntent.Banking)
        {
            _response = response;
            _shouldFail = shouldFail;
            _intent = intent;
        }

        public Task<AIRequestIntent> AnalyzeRequestAsync(
            IReadOnlyList<AIChatMessageDto> messages)
        {
            ReceivedMessages = messages.ToList();
            return Task.FromResult(_intent);
        }

        public Task<string> GetResponseAsync(
            IReadOnlyList<AIChatMessageDto> messages,
            IReadOnlyList<AITransactionContextDto>? transactionContext,
            AIRequestIntent intent)
        {
            WasCalled = true;
            ReceivedMessages = messages.ToList();
            ReceivedTransactionContext = transactionContext?.ToList();
            ReceivedIntent = intent;

            if (_shouldFail)
            {
                throw new InvalidOperationException(
                    "Simulated AI service failure.");
            }

            return Task.FromResult(_response);
        }
    }
}
