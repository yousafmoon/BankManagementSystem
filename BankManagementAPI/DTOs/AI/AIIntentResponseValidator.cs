using System.ComponentModel.DataAnnotations;

namespace BankManagementAPI.DTOs.AI;

public static class AIIntentResponseValidator
{
    public static IReadOnlyList<ValidationResult> Validate(AIIntentResponse? response)
    {
        var errors = new List<ValidationResult>();

        if (response is null)
        {
            errors.Add(new ValidationResult("Response is required."));
            return errors.AsReadOnly();
        }

        if (string.IsNullOrWhiteSpace(response.Intent))
        {
            errors.Add(new ValidationResult(
                "Intent is required.",
                new[] { nameof(AIIntentResponse.Intent) }));
        }
        else
        {
            bool? expectedRequiresAccountData = response.Intent switch
            {
                "account_balance" => true,
                "transaction_history" => true,
                "general_question" => false,
                _ => null
            };

            if (expectedRequiresAccountData is null)
            {
                errors.Add(new ValidationResult(
                    "Intent is not supported.",
                    new[] { nameof(AIIntentResponse.Intent) }));
            }
            else if (response.RequiresAccountData != expectedRequiresAccountData.Value)
            {
                errors.Add(new ValidationResult(
                    "RequiresAccountData does not match the intent.",
                    new[] { nameof(AIIntentResponse.RequiresAccountData) }));
            }
        }

        if (string.IsNullOrWhiteSpace(response.Message))
        {
            errors.Add(new ValidationResult(
                "Message is required.",
                new[] { nameof(AIIntentResponse.Message) }));
        }

        return errors.AsReadOnly();
    }
}
