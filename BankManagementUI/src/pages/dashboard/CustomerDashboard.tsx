import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import type { BankAccountResponse } from "../../types/bankAccount";
import type { BankTransactionResponse } from "../../types/bankTransaction";
import type { CustomerResponse } from "../../types/customer";
import { getMyBankAccounts } from "../../services/bankAccountService";
import { getApiErrorMessage } from "../../services/apiErrors";
import { getAccountTransactions } from "../../services/bankTransactionService";
import { getMyCustomerProfile } from "../../services/customerService";
import { formatAmount, formatDate } from "../../utils/formatting";
import CustomerDocuments from "../../components/customer/CustomerDocuments";

type CustomerDashboardState =
  | { status: "loading" }
  | { status: "error"; message: string }
  | {
      status: "loaded";
      profile: CustomerResponse;
      accounts: BankAccountResponse[];
      transactions: BankTransactionResponse[];
      transactionsError: boolean;
    };

function CustomerDashboard() {
  const [state, setState] = useState<CustomerDashboardState>({
    status: "loading",
  });

  useEffect(() => {
    const controller = new AbortController();

    async function loadDashboard() {
      try {
        const [profile, accounts] = await Promise.all([
          getMyCustomerProfile(controller.signal),
          getMyBankAccounts(controller.signal),
        ]);

        if (controller.signal.aborted) {
          return;
        }

        const transactionResults = await Promise.allSettled(
          accounts.map((account) =>
            getAccountTransactions(account.id, controller.signal),
          ),
        );

        if (controller.signal.aborted) {
          return;
        }

        const transactions = transactionResults
          .filter(
            (
              result,
            ): result is PromiseFulfilledResult<BankTransactionResponse[]> =>
              result.status === "fulfilled",
          )
          .flatMap((result) => result.value)
          .sort(
            (left, right) =>
              new Date(right.createdAt).getTime() -
              new Date(left.createdAt).getTime(),
          )
          .slice(0, 5);

        setState({
          status: "loaded",
          profile,
          accounts,
          transactions,
          transactionsError: transactionResults.some(
            (result) => result.status === "rejected",
          ),
        });
      } catch (error: unknown) {
        if (!controller.signal.aborted) {
          setState({
            status: "error",
            message: getApiErrorMessage(
              error,
              "Your dashboard could not be loaded.",
            ),
          });
        }
      }
    }

    void loadDashboard();

    return () => controller.abort();
  }, []);

  return (
    <div className="mx-auto max-w-7xl space-y-6">
      {state.status === "loading" && (
        <p className="rounded-xl bg-white p-6 text-slate-600" role="status">
          Loading your dashboard...
        </p>
      )}

      {state.status === "error" && (
        <p
          className="rounded-xl border border-red-200 bg-red-50 p-6 text-red-700"
          role="alert"
        >
          {state.message}
        </p>
      )}

      {state.status === "loaded" && (
        <>
          <section className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
            <p className="text-sm font-semibold uppercase tracking-[0.16em] text-cyan-700">
              Your banking
            </p>
            <h2 className="mt-2 text-2xl font-bold text-[#0b1f3a]">
              Welcome, {state.profile.firstName}
            </h2>
            <p className="mt-2 text-slate-600">
              Your account overview is based on information from your profile
              and accounts.
            </p>
          </section>

          <section
            aria-label="Your accounts"
            className="rounded-xl border border-slate-200 bg-white shadow-sm"
          >
            <div className="flex items-center justify-between border-b border-slate-100 px-5 py-4">
              <div>
                <h2 className="font-bold text-[#0b1f3a]">Your accounts</h2>
                <p className="text-sm text-slate-500">
                  {state.accounts.length} active{" "}
                  {state.accounts.length === 1 ? "account" : "accounts"}
                </p>
              </div>
              <Link
                className="text-sm font-semibold text-cyan-800 hover:text-cyan-950"
                to="/accounts"
              >
                Manage accounts
              </Link>
            </div>

            {state.accounts.length === 0 ? (
              <p className="p-6 text-slate-600">
                You do not have any active bank accounts.
              </p>
            ) : (
              <div className="grid gap-4 p-5 sm:grid-cols-2">
                {state.accounts.map((account) => (
                  <article
                    className="rounded-xl border border-slate-200 p-4"
                    key={account.id}
                  >
                    <p className="text-sm text-slate-500">
                      {account.accountType}
                    </p>
                    <p className="mt-1 font-semibold text-slate-900">
                      {account.accountNumber}
                    </p>
                    <p className="mt-3 text-2xl font-bold text-[#0b1f3a]">
                      {formatAmount(account.balance)}
                    </p>
                    <p className="mt-1 text-xs text-slate-500">
                      Current balance
                    </p>
                  </article>
                ))}
              </div>
            )}
          </section>

          <section className="grid gap-6 lg:grid-cols-[0.8fr_1.2fr]">
            <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
              <h2 className="font-bold text-[#0b1f3a]">Quick actions</h2>
              <p className="mt-1 text-sm text-slate-500">
                Start an operation using one of your active accounts.
              </p>
              <div className="mt-4 flex flex-wrap gap-3">
                <Link
                  className="rounded-lg bg-[#0b1f3a] px-4 py-2 text-sm font-semibold text-white hover:bg-[#123258]"
                  to="/deposits"
                >
                  Deposit
                </Link>
                <Link
                  className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50"
                  to="/withdrawals"
                >
                  Withdraw
                </Link>
                <Link
                  className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50"
                  to="/transfer"
                >
                  Transfer
                </Link>
                <Link
                  className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50"
                  to="/beneficiaries"
                >
                  Beneficiaries
                </Link>
              </div>
            </div>

            <div className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
              <div className="border-b border-slate-100 px-5 py-4">
                <h2 className="font-bold text-[#0b1f3a]">
                  Recent transactions
                </h2>
                <p className="text-sm text-slate-500">
                  Recent history from your accounts
                </p>
              </div>

              {state.transactionsError ? (
                <p className="p-5 text-sm text-amber-800" role="status">
                  Some transaction histories could not be loaded.
                </p>
              ) : state.transactions.length === 0 ? (
                <p className="p-5 text-slate-600">
                  No transactions to display.
                </p>
              ) : (
                <div className="overflow-x-auto">
                  <table className="min-w-[560px] w-full text-left text-sm">
                    <thead className="bg-slate-50 text-xs uppercase text-slate-500">
                      <tr>
                        <th className="px-4 py-3">ID</th>
                        <th className="px-4 py-3">Type</th>
                        <th className="px-4 py-3 text-right">Amount</th>
                        <th className="px-4 py-3">Date</th>
                      </tr>
                    </thead>
                    <tbody>
                      {state.transactions.map((transaction) => (
                        <tr
                          className="border-t border-slate-100"
                          key={transaction.id}
                        >
                          <td className="px-4 py-3">{transaction.id}</td>
                          <td className="px-4 py-3">
                            {transaction.transactionType}
                          </td>
                          <td className="px-4 py-3 text-right">
                            {formatAmount(transaction.amount)}
                          </td>
                          <td className="whitespace-nowrap px-4 py-3">
                            {formatDate(transaction.createdAt)}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}

              <div className="border-t border-slate-100 px-5 py-3">
                <Link
                  className="text-sm font-semibold text-cyan-800 hover:text-cyan-950"
                  to="/transaction-history"
                >
                  View transaction history
                </Link>
              </div>
            </div>
          </section>

          {/* Customer Azure Blob Storage document management */}
          <CustomerDocuments />
        </>
      )}
    </div>
  );
}

export default CustomerDashboard;
