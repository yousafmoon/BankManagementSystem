namespace BankManagementAPI.DTOs;

public record AITransactionContextDto(
    string TransactionType,
    decimal Amount,
    decimal? BalanceAfter,
    DateTime CreatedAt);
