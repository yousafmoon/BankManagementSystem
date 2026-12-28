using System.Text.Json.Serialization;

namespace BankManagementAPI.DTOs.AI;

public sealed record AIIntentResponse(
    [property: JsonPropertyName("intent")] string Intent,
    [property: JsonPropertyName("requiresAccountData")] bool RequiresAccountData,
    [property: JsonPropertyName("message")] string Message);
