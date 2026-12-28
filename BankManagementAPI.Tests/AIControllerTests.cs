
using BankManagementAPI.Controllers;
using BankManagementAPI.DTOs;
using BankManagementAPI.Identity;
using BankManagementAPI.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Security.Claims;

namespace BankManagementAPI.Tests;

public class AIControllerTests
{
    [Fact]
    public async Task GetConversations_ReturnsForbidWhenUserHasNoCustomer()
    {
        var controller = CreateController(
            new FakeAIConversationService(),
            new FakeUserManager(null));

        var result = await controller.GetConversations();

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task GetConversations_ReturnsOkForCustomer()
    {
        var customer = new ApplicationUser
        {
            Id = "user-1",
            CustomerId = 10
        };

        var controller = CreateController(
            new FakeAIConversationService(),
            new FakeUserManager(customer));

        var result = await controller.GetConversations();

        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public async Task SendMessage_ReturnsBadRequestForEmptyMessage()
    {
        var controller = CreateController(
            new FakeAIConversationService(),
            new FakeUserManager(null));

        var request = new SendAIMessageRequest(" ");

        var result = await controller.SendMessage(1, request);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task SendMessage_ReturnsForbidWhenUserHasNoCustomer()
    {
        var controller = CreateController(
            new FakeAIConversationService(),
            new FakeUserManager(null));

        var request = new SendAIMessageRequest(
            "How can I check my balance?");

        var result = await controller.SendMessage(1, request);

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task SendMessage_ReturnsNotFoundWhenConversationDoesNotExist()
    {
        var customer = new ApplicationUser
        {
            Id = "user-1",
            CustomerId = 10
        };

        var controller = CreateController(
            new FakeAIConversationService
            {
                SendMessageResult = null
            },
            new FakeUserManager(customer));

        var request = new SendAIMessageRequest(
            "How can I check my balance?");

        var result = await controller.SendMessage(100, request);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task SendMessage_ReturnsOkWhenMessageIsSuccessful()
    {
        var customer = new ApplicationUser
        {
            Id = "user-1",
            CustomerId = 10
        };

        var controller = CreateController(
            new FakeAIConversationService
            {
                SendMessageResult =
                    "Your balance is available on your dashboard."
            },
            new FakeUserManager(customer));

        var request = new SendAIMessageRequest(
            "How can I check my balance?");

        var result = await controller.SendMessage(1, request);

        var okResult = Assert.IsType<OkObjectResult>(result);

        var response = Assert.IsType<AIChatResponse>(
            okResult.Value);

        Assert.Equal(
            "Your balance is available on your dashboard.",
            response.Response);
    }

    private static AIController CreateController(
        IAIConversationService conversationService,
        UserManager<ApplicationUser> userManager)
    {
        var controller = new AIController(
            conversationService,
            userManager,
            NullLogger<AIController>.Instance);

        var identity = new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "user-1")
            },
            "TestAuthentication");

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(identity)
            }
        };

        return controller;
    }

    private sealed class FakeAIConversationService
        : IAIConversationService
    {
        public string? SendMessageResult { get; set; }

        public Task<AIConversationDto> CreateConversationAsync(
            int customerId)
        {
            return Task.FromResult(
                new AIConversationDto(
                    1,
                    "New Conversation",
                    DateTime.UtcNow,
                    DateTime.UtcNow));
        }

        public Task<IReadOnlyList<AIConversationDto>>
            GetConversationsAsync(int customerId)
        {
            IReadOnlyList<AIConversationDto> result =
                Array.Empty<AIConversationDto>();

            return Task.FromResult(result);
        }

        public Task<AIConversationDetailDto?> GetConversationAsync(
            int customerId,
            int conversationId)
        {
            return Task.FromResult<AIConversationDetailDto?>(null);
        }

        public Task<string?> SendMessageAsync(
            int customerId,
            int conversationId,
            string content)
        {
            return Task.FromResult(SendMessageResult);
        }
    }

    private sealed class FakeUserManager
        : UserManager<ApplicationUser>
    {
        private readonly ApplicationUser? _user;

        public FakeUserManager(ApplicationUser? user)
            : base(
                new FakeUserStore(),
                new OptionsWrapper<IdentityOptions>(
                    new IdentityOptions()),
                null!,
                Array.Empty<IUserValidator<ApplicationUser>>(),
                Array.Empty<IPasswordValidator<ApplicationUser>>(),
                null!,
                new IdentityErrorDescriber(),
                null!,
                NullLogger<UserManager<ApplicationUser>>.Instance)
        {
            _user = user;
        }

        public override Task<ApplicationUser?> FindByIdAsync(
            string userId)
        {
            return Task.FromResult(_user);
        }
    }

    private sealed class FakeUserStore : IUserStore<ApplicationUser>
    {
        public Task<string> GetUserIdAsync(
            ApplicationUser user,
            CancellationToken cancellationToken)
                {
                    return Task.FromResult(user.Id);
                }

        public Task<string?> GetUserNameAsync(
            ApplicationUser user,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<string?>(user.UserName);
        }

        public Task SetUserNameAsync(
            ApplicationUser user,
            string? userName,
            CancellationToken cancellationToken)
        {
            user.UserName = userName;
            return Task.CompletedTask;
        }

        public Task<string?> GetNormalizedUserNameAsync(
            ApplicationUser user,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<string?>(user.NormalizedUserName);
        }

        public Task SetNormalizedUserNameAsync(
            ApplicationUser user,
            string? normalizedName,
            CancellationToken cancellationToken)
        {
            user.NormalizedUserName = normalizedName;
            return Task.CompletedTask;
        }

        public Task<IdentityResult> CreateAsync(
            ApplicationUser user,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(IdentityResult.Success);
        }

        public Task<IdentityResult> UpdateAsync(
            ApplicationUser user,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(IdentityResult.Success);
        }

        public Task<IdentityResult> DeleteAsync(
            ApplicationUser user,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(IdentityResult.Success);
        }

        public Task<ApplicationUser?> FindByIdAsync(
            string userId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<ApplicationUser?>(null);
        }

        public Task<ApplicationUser?> FindByNameAsync(
            string normalizedUserName,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<ApplicationUser?>(null);
        }

        public void Dispose()
        {
        }
    }
}
