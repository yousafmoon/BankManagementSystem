import { useEffect, useState } from "react";
import type { AdminRecentTransactionResponse } from "../../types/dashboard";
import { getApiErrorMessage } from "../../services/apiErrors";
import { getRecentTransactions } from "../../services/dashboardService";
import { formatAmount, formatDate } from "../../utils/formatting";

type AdminTransactionsState =
  | { status: "loading" }
  | { status: "error"; message: string }
  | { status: "empty" }
  | {
      status: "loaded";
      transactions: AdminRecentTransactionResponse[];
    };

function AdminTransactionsPage() {
  const [state, setState] = useState<AdminTransactionsState>({
    status: "loading",
  });

  useEffect(() => {
    const controller = new AbortController();
    getRecentTransactions(controller.signal)
      .then((transactions) => {
        if (!controller.signal.aborted) {
          setState(
            transactions.length === 0
              ? { status: "empty" }
              : { status: "loaded", transactions },
          );
        }
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setState({
            status: "error",
            message: getApiErrorMessage(
              error,
              "Admin transaction activity could not be loaded.",
            ),
          });
        }
      });

    return () => controller.abort();
  }, []);

  return (
    <div className="mx-auto max-w-7xl space-y-6">
      <section>
        <p className="text-sm font-semibold uppercase tracking-[0.16em] text-cyan-700">
          Administration
        </p>
        <h2 className="mt-2 text-2xl font-bold text-[#0b1f3a]">
          Transaction monitoring
        </h2>
        <p className="mt-2 text-slate-600">
          The Admin API currently returns the ten most recent transactions.
        </p>
      </section>

      {state.status === "loading" && (
        <p className="rounded-xl bg-white p-6 text-slate-600" role="status">
          Loading recent transactions...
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
      {state.status === "empty" && (
        <p className="rounded-xl border border-slate-200 bg-white p-6 text-slate-600">
          No transactions to display.
        </p>
      )}
      {state.status === "loaded" && (
        <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
          <div className="overflow-x-auto">
            <table className="min-w-[700px] w-full text-left text-sm">
              <thead className="bg-slate-50 text-xs uppercase text-slate-500">
                <tr>
                  <th className="px-4 py-3">Transaction ID</th>
                  <th className="px-4 py-3">Account number</th>
                  <th className="px-4 py-3">Type</th>
                  <th className="px-4 py-3 text-right">Amount</th>
                  <th className="px-4 py-3">Date</th>
                </tr>
              </thead>
              <tbody>
                {state.transactions.map((transaction) => (
                  <tr
                    className="border-t border-slate-100"
                    key={transaction.transactionId}
                  >
                    <td className="px-4 py-4 font-medium">
                      {transaction.transactionId}
                    </td>
                    <td className="px-4 py-4 text-slate-600">
                      {transaction.accountNumber ?? "Not provided"}
                    </td>
                    <td className="px-4 py-4 text-slate-600">
                      {transaction.transactionType}
                    </td>
                    <td className="px-4 py-4 text-right">
                      {formatAmount(transaction.amount)}
                    </td>
                    <td className="whitespace-nowrap px-4 py-4 text-slate-600">
                      {formatDate(transaction.transactionDate)}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}
    </div>
  );
}

export default AdminTransactionsPage;
