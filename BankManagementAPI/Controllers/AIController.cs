
using BankManagementAPI.DTOs;
using BankManagementAPI.Identity;
using BankManagementAPI.Logging;
using BankManagementAPI.Services;
using BankManagementAPI.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.ClientModel;
using System.Security.Claims;

namespace BankManagementAPI.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = "Customer")]
[EnableRateLimiting("AI")]
public class AIController : ControllerBase
{
    private readonly IAIConversationService _conversationService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<AIController> _logger;

    public AIController(
        IAIConversationService conversationService,
        UserManager<ApplicationUser> userManager,
        ILogger<AIController> logger)
    {
        _conversationService = conversationService;
        _userManager = userManager;
        _logger = logger;
    }

    // POST: api/AI/conversations
    [HttpPost("conversations")]
    public async Task<IActionResult> CreateConversation()
    {
        var customerId = await GetCustomerIdAsync();

        if (customerId is null)
            return Forbid();

        var conversation =
            await _conversationService.CreateConversationAsync(
                customerId.Value);

        return Ok(conversation);
    }

    // GET: api/AI/conversations
    [HttpGet("conversations")]
    public async Task<IActionResult> GetConversations()
    {
        var customerId = await GetCustomerIdAsync();

        if (customerId is null)
            return Forbid();

        var conversations =
            await _conversationService.GetConversationsAsync(
                customerId.Value);

        return Ok(conversations);
    }

    // GET: api/AI/conversations/{id}
    [HttpGet("conversations/{id:int}")]
    public async Task<IActionResult> GetConversation(int id)
    {
        var customerId = await GetCustomerIdAsync();

        if (customerId is null)
            return Forbid();

        var conversation =
            await _conversationService.GetConversationAsync(
                customerId.Value,
                id);

        if (conversation is null)
            return NotFound("Conversation not found.");

        return Ok(conversation);
    }

    // POST: api/AI/conversations/{id}/messages
    [HttpPost("conversations/{id:int}/messages")]
    public async Task<IActionResult> SendMessage(
        int id,
        [FromBody] SendAIMessageRequest request)
    {
        if (request is null ||
            string.IsNullOrWhiteSpace(request.Content) ||
            request.Content.Length > 4000)
        {
            return BadRequest(
                "Message must contain between 1 and 4000 characters.");
        }

        var customerId = await GetCustomerIdAsync();

        if (customerId is null)
            return Forbid();

        try
        {
            var response =
                await _conversationService.SendMessageAsync(
                    customerId.Value,
                    id,
                    request.Content);

            if (response is null)
                return NotFound("Conversation not found.");

            return Ok(new AIChatResponse(response));
        }
        catch (ClientResultException exception)
            when (exception.Status == 429)
        {
            _logger.LogError(
                LoggingEventIds.AiOperationFailed,
                "OpenAI quota or rate limit error. Status: {Status} ErrorType: {ErrorType}",
                exception.Status,
                exception.GetType().Name);

            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                "The AI service is temporarily unavailable. Please try again later.");
        }
        catch (ClientResultException exception)
        {
            _logger.LogError(
                LoggingEventIds.AiOperationFailed,
                "OpenAI API error. Status: {Status} ErrorType: {ErrorType}",
                exception.Status,
                exception.GetType().Name);

            return StatusCode(
                StatusCodes.Status502BadGateway,
                "The AI service could not process the request.");
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogError(
                LoggingEventIds.AiOperationFailed,
                "AI service configuration or response error. ErrorType: {ErrorType}",
                exception.GetType().Name);

            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                "The AI service is temporarily unavailable. Please try again later.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                LoggingEventIds.AiOperationFailed,
                "Unexpected error while processing AI conversation. ErrorType: {ErrorType}",
                exception.GetType().Name);

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                "An unexpected error occurred. Please try again later.");
        }
    }

    private async Task<int?> GetCustomerIdAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return null;

        var applicationUser =
            await _userManager.FindByIdAsync(userId);

        return applicationUser?.CustomerId;
    }
}

public record AIChatResponse(string Response);
