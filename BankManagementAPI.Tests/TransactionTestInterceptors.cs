using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BankManagementAPI.Tests;

internal sealed class RecordingTransactionInterceptor(IList<string> events)
    : DbTransactionInterceptor
{
    public override Task TransactionCommittedAsync(
        DbTransaction transaction,
        TransactionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        events.Add("database-commit");
        return Task.CompletedTask;
    }
}

internal sealed class FailingTransactionCommitInterceptor : DbTransactionInterceptor
{
    public bool FailNextCommit { get; set; }

    public override ValueTask<InterceptionResult> TransactionCommittingAsync(
        DbTransaction transaction,
        TransactionEventData eventData,
        InterceptionResult result,
        CancellationToken cancellationToken = default)
    {
        if (FailNextCommit)
        {
            FailNextCommit = false;
            throw new InvalidOperationException("Injected test commit failure.");
        }

        return ValueTask.FromResult(result);
    }
}
