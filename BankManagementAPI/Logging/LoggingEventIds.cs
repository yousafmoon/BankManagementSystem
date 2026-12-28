using Microsoft.Extensions.Logging;

namespace BankManagementAPI.Logging;

public static class LoggingEventIds
{
    public static readonly EventId UnhandledRequest = new(1900, nameof(UnhandledRequest));

    public static readonly EventId AuthenticationSucceeded = new(1000, nameof(AuthenticationSucceeded));
    public static readonly EventId AuthenticationFailed = new(1001, nameof(AuthenticationFailed));
    public static readonly EventId TokenValidationFailed = new(1002, nameof(TokenValidationFailed));
    public static readonly EventId AuthorizationDenied = new(1100, nameof(AuthorizationDenied));
    public static readonly EventId AuthorizationChallenged = new(1101, nameof(AuthorizationChallenged));

    public static readonly EventId RegistrationSucceeded = new(1003, nameof(RegistrationSucceeded));
    public static readonly EventId RegistrationRejected = new(1004, nameof(RegistrationRejected));
    public static readonly EventId LoginSucceeded = new(1005, nameof(LoginSucceeded));
    public static readonly EventId LoginRejected = new(1006, nameof(LoginRejected));

    public static readonly EventId CustomerCreated = new(1200, nameof(CustomerCreated));
    public static readonly EventId CustomerUpdated = new(1201, nameof(CustomerUpdated));
    public static readonly EventId CustomerDeleted = new(1202, nameof(CustomerDeleted));
    public static readonly EventId AccountCreated = new(1300, nameof(AccountCreated));
    public static readonly EventId AccountUpdated = new(1301, nameof(AccountUpdated));
    public static readonly EventId AccountClosed = new(1302, nameof(AccountClosed));
    public static readonly EventId DepositCompleted = new(1400, nameof(DepositCompleted));
    public static readonly EventId WithdrawalCompleted = new(1401, nameof(WithdrawalCompleted));
    public static readonly EventId TransferCompleted = new(1402, nameof(TransferCompleted));
    public static readonly EventId TransactionRejected = new(1403, nameof(TransactionRejected));
    public static readonly EventId TransactionRollbackFailed = new(1404, nameof(TransactionRollbackFailed));
    public static readonly EventId BeneficiaryCreated = new(1500, nameof(BeneficiaryCreated));
    public static readonly EventId BeneficiaryUpdated = new(1501, nameof(BeneficiaryUpdated));
    public static readonly EventId BeneficiaryDeactivated = new(1502, nameof(BeneficiaryDeactivated));

    public static readonly EventId AiOperationCompleted = new(1700, nameof(AiOperationCompleted));
    public static readonly EventId AiOperationFailed = new(1701, nameof(AiOperationFailed));
    public static readonly EventId DocumentOperationCompleted = new(1600, nameof(DocumentOperationCompleted));
    public static readonly EventId DocumentOperationFailed = new(1601, nameof(DocumentOperationFailed));
    public static readonly EventId EmailOperationCompleted = new(1800, nameof(EmailOperationCompleted));
    public static readonly EventId EmailOperationFailed = new(1801, nameof(EmailOperationFailed));
}
