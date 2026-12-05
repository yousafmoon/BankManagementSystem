import type {
  AdminRecentTransactionResponse,
  RecentTransactionsState,
} from "../../types/dashboard";
import { formatAmount, formatDate } from "../../utils/formatting";

interface RecentTransactionsProps {
  state: RecentTransactionsState;
}

function renderTransaction(transaction: AdminRecentTransactionResponse) {
  return (
    <tr className="border-t border-slate-100" key={transaction.transactionId}>
      <td className="whitespace-nowrap px-4 py-4 font-medium text-slate-900">
        {transaction.transactionId}
      </td>
      <td className="whitespace-nowrap px-4 py-4 text-slate-600">
        {transaction.accountNumber ?? "Not provided"}
      </td>
      <td className="whitespace-nowrap px-4 py-4 text-slate-600">
        {transaction.transactionType}
      </td>
      <td className="whitespace-nowrap px-4 py-4 text-right font-medium text-slate-900">
        {formatAmount(transaction.amount)}
      </td>
      <td className="whitespace-nowrap px-4 py-4 text-slate-600">
        {formatDate(transaction.transactionDate)}
      </td>
    </tr>
  );
}

function RecentTransactions({ state }: RecentTransactionsProps) {
  return (
    <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm shadow-slate-200/50">
      <div className="flex flex-col gap-1 border-b border-slate-100 px-5 py-5 sm:px-6">
        <h2 className="text-lg font-bold text-[#0b1f3a]">
          Recent transactions
        </h2>
        <p className="text-sm text-slate-500">Latest account activity</p>
      </div>

      <div className="overflow-x-auto">
        <table className="min-w-[640px] w-full text-left text-sm">
          <thead className="bg-slate-50 text-xs uppercase tracking-wide text-slate-500">
            <tr>
              <th className="px-4 py-3 font-semibold">Transaction ID</th>
              <th className="px-4 py-3 font-semibold">Account</th>
              <th className="px-4 py-3 font-semibold">Type</th>
              <th className="px-4 py-3 text-right font-semibold">Amount</th>
              <th className="px-4 py-3 font-semibold">Transaction date</th>
            </tr>
          </thead>
          <tbody>
            {state.status === "loaded" &&
              state.transactions.map(renderTransaction)}
            {state.status !== "loaded" && (
              <tr>
                <td
                  className={`px-6 py-12 text-center ${
                    state.status === "error"
                      ? "text-red-700"
                      : "text-slate-500"
                  }`}
                  colSpan={5}
                  role={
                    state.status === "error"
                      ? "alert"
                      : state.status === "loading"
                        ? "status"
                        : undefined
                  }
                >
                  {state.status === "loading" && "Loading transactions..."}
                  {state.status === "error" && state.message}
                  {state.status === "empty" && "No transactions to display."}
                </td>
              </tr>
            )}
            {state.status === "loaded" && state.transactions.length === 0 && (
              <tr>
                <td className="px-6 py-12 text-center text-slate-500" colSpan={5}>
                  No transactions to display.
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

    </section>
  );
}

export default RecentTransactions;
