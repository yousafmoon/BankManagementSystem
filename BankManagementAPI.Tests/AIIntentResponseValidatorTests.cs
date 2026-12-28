using BankManagementAPI.DTOs.AI;

namespace BankManagementAPI.Tests;

public class AIIntentResponseValidatorTests
{
    [Theory]
    [InlineData("account_balance", true)]
    [InlineData("transaction_history", true)]
    [InlineData("general_question", false)]
    public void Validate_AcceptsSupportedIntentAndMatchingAccountDataFlag(
        string intent,
        bool requiresAccountData)
    {
        var response = new AIIntentResponse(
            intent,
            requiresAccountData,
            "A valid message.");

        var errors = AIIntentResponseValidator.Validate(response);

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("unsupported_intent")]
    public void Validate_RejectsMissingOrUnknownIntent(string? intent)
    {
        var response = new AIIntentResponse(
            intent!,
            true,
            "A valid message.");

        var errors = AIIntentResponseValidator.Validate(response);

        Assert.Contains(
            errors,
            error => error.MemberNames.Contains(nameof(AIIntentResponse.Intent)));
    }

    [Theory]
    [InlineData("account_balance", false)]
    [InlineData("transaction_history", false)]
    [InlineData("general_question", true)]
    public void Validate_RejectsInconsistentAccountDataFlag(
        string intent,
        bool requiresAccountData)
    {
        var response = new AIIntentResponse(
            intent,
            requiresAccountData,
            "A valid message.");

        var errors = AIIntentResponseValidator.Validate(response);

        Assert.Contains(
            errors,
            error => error.MemberNames.Contains(
                nameof(AIIntentResponse.RequiresAccountData)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public void Validate_RejectsMissingOrWhitespaceMessage(string? message)
    {
        var response = new AIIntentResponse(
            "general_question",
            false,
            message!);

        var errors = AIIntentResponseValidator.Validate(response);

        Assert.Contains(
            errors,
            error => error.MemberNames.Contains(nameof(AIIntentResponse.Message)));
    }

    [Fact]
    public void Validate_RejectsNullResponse()
    {
        var errors = AIIntentResponseValidator.Validate(null);

        Assert.NotEmpty(errors);
    }
}
