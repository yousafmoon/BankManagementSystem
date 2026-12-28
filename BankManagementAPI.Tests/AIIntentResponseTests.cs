using System.Text.Json;
using BankManagementAPI.DTOs.AI;

namespace BankManagementAPI.Tests;

public class AIIntentResponseTests
{
    [Fact]
    public void Deserialize_ReadsAllProperties()
    {
        const string json = """
            {
              "intent": "account_balance",
              "requiresAccountData": true,
              "message": "Checking your account balance."
            }
            """;

        var response = JsonSerializer.Deserialize<AIIntentResponse>(json);

        Assert.NotNull(response);
        Assert.Equal("account_balance", response.Intent);
        Assert.True(response.RequiresAccountData);
        Assert.Equal("Checking your account balance.", response.Message);
    }

    [Fact]
    public void Serialize_UsesExpectedJsonPropertyNamesAndValues()
    {
        var response = new AIIntentResponse(
            "account_balance",
            true,
            "Checking your account balance.");

        var json = JsonSerializer.Serialize(response);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.Equal("account_balance", root.GetProperty("intent").GetString());
        Assert.True(root.GetProperty("requiresAccountData").GetBoolean());
        Assert.Equal(
            "Checking your account balance.",
            root.GetProperty("message").GetString());
    }
}
