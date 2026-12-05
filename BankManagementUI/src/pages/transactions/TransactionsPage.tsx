import { useEffect, useState, type FormEvent } from "react";
import { useAuth } from "../../context/useAuth";
import type { BankAccountResponse } from "../../types/bankAccount";
import type { BankTransactionResponse } from "../../types/bankTransaction";
import type { BeneficiaryResponse } from "../../types/beneficiary";
import { getMyBankAccounts } from "../../services/bankAccountService";
import { getApiErrorMessage } from "../../services/apiErrors";
import {
  depositToAccount,
  getAccountTransactions,
  transferToAccount,
  withdrawFromAccount,
} from "../../services/bankTransactionService";
import { getBeneficiaries } from "../../services/beneficiaryService";
import { formatAmount, formatDate } from "../../utils/formatting";

type TransactionPageState =
  | { status: "loading" }
  | { status: "error"; message: string }
  | {
      status: "loaded";
      accounts: BankAccountResponse[];
      beneficiaries: BeneficiaryResponse[];
    };

type HistoryState =
  | { status: "loading" }
  | { status: "error"; message: string }
  | { status: "loaded"; transactions: BankTransactionResponse[] };

type Operation = "deposit" | "withdraw" | "transfer";
type TransactionPageMode = Operation | "history";

interface TransactionsPageProps {
  mode: TransactionPageMode;
}

function isValidAmount(value: string): boolean {
  if (!/^\d+(?:\.\d{1,2})?$/.test(value)) {
    return false;
  }
  const amount = Number(value);
  return amount > 0 && amount <= 999999999999.99;
}

function TransactionsPage({ mode }: TransactionsPageProps) {
  const { user } = useAuth();
  const customerId = user?.customerId ?? null;
  const operation = mode === "history" ? null : mode;
  const [pageState, setPageState] = useState<TransactionPageState>({
    status: "loading",
  });
  const [accountId, setAccountId] = useState("");
  const [historyState, setHistoryState] = useState<HistoryState>({
    status: "loading",
  });
  const [amount, setAmount] = useState("");
  const [beneficiaryId, setBeneficiaryId] = useState("");
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [message, setMessage] = useState("");
  const [isError, setIsError] = useState(false);
  const selectedAccount =
    pageState.status === "loaded"
      ? pageState.accounts.find(
          (account) => account.id === Number(accountId),
        )
      : undefined;

  useEffect(() => {
    const controller = new AbortController();
    if (customerId === null) {
      void Promise.resolve().then(() => {
        if (!controller.signal.aborted) {
          setPageState({
            status: "error",
            message: "Your session does not include a customer profile.",
          });
        }
      });
      return () => controller.abort();
    }

    Promise.all([
      getMyBankAccounts(controller.signal),
      mode === "transfer"
        ? getBeneficiaries(customerId, controller.signal)
        : Promise.resolve([] as BeneficiaryResponse[]),
    ])
      .then(([accounts, beneficiaries]) => {
        if (controller.signal.aborted) {
          return;
        }
        setPageState({ status: "loaded", accounts, beneficiaries });
        setAccountId((current) =>
          current && accounts.some((account) => account.id === Number(current))
            ? current
            : accounts[0]?.id.toString() ?? "",
        );
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setPageState({
            status: "error",
            message: getApiErrorMessage(
              error,
              "Your transaction options could not be loaded.",
            ),
          });
        }
      });

    return () => controller.abort();
  }, [customerId, mode]);

  useEffect(() => {
    if (!accountId) {
      return;
    }

    const controller = new AbortController();
    getAccountTransactions(Number(accountId), controller.signal)
      .then((transactions) => {
        if (!controller.signal.aborted) {
          setHistoryState({ status: "loaded", transactions });
        }
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setHistoryState({
            status: "error",
            message: getApiErrorMessage(
              error,
              "Transaction history could not be loaded.",
            ),
          });
        }
      });

    return () => controller.abort();
  }, [accountId]);

  async function refreshHistory(selectedAccountId: number) {
    const [accounts, transactions] = await Promise.all([
      getMyBankAccounts(),
      getAccountTransactions(selectedAccountId),
    ]);
    setPageState((current) =>
      current.status === "loaded"
        ? { ...current, accounts }
        : current,
    );
    setHistoryState({ status: "loaded", transactions });
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage("");
    setIsError(false);
    if (operation === null) {
      return;
    }

    const selectedAccountId = Number(accountId);
    const amountIsValid = isValidAmount(amount);

    if (
      pageState.status !== "loaded" ||
      !pageState.accounts.some((account) => account.id === selectedAccountId)
    ) {
      setMessage("Select one of your active accounts.");
      setIsError(true);
      return;
    }
    if (!amountIsValid) {
      setMessage("Enter an amount greater than zero with up to two decimals.");
      setIsError(true);
      return;
    }

    const selectedBeneficiary =
      operation === "transfer"
        ? pageState.beneficiaries.find(
            (beneficiary) => beneficiary.id === Number(beneficiaryId),
          )
        : undefined;
    if (operation === "transfer" && !selectedBeneficiary) {
      setMessage("Select one of your saved beneficiaries to transfer to.");
      setIsError(true);
      return;
    }

    const amountNumber = Number(amount);
    const confirmation =
      operation === "transfer"
        ? `Transfer ${formatAmount(amountNumber)} to ${selectedBeneficiary?.nickname}?`
        : `${operation === "deposit" ? "Deposit" : "Withdraw"} ${formatAmount(amountNumber)} ${
            operation === "deposit" ? "into" : "from"
          } the selected account?`;
    if (!window.confirm(confirmation)) {
      return;
    }

    setIsSubmitting(true);
    try {
      if (operation === "deposit") {
        const result = await depositToAccount(selectedAccountId, {
          amount: amountNumber,
        });
        setMessage(
          `Deposit confirmed. Transaction ID: ${result.id}; reference: ${result.referenceNumber}.`,
        );
      } else if (operation === "withdraw") {
        const result = await withdrawFromAccount(selectedAccountId, {
          amount: amountNumber,
        });
        setMessage(
          `Withdrawal confirmed. Transaction ID: ${result.id}; reference: ${result.referenceNumber}.`,
        );
      } else if (selectedBeneficiary) {
        const result = await transferToAccount(selectedAccountId, {
          receiverAccountId: selectedBeneficiary.beneficiaryAccountId,
          amount: amountNumber,
        });
        setMessage(
          `Transfer confirmed by the API. Transaction records: ${result
            .map((transaction) => transaction.id)
            .join(", ")}.`,
        );
      }

      setAmount("");
      try {
        await refreshHistory(selectedAccountId);
      } catch (error: unknown) {
        setMessage(
          `The transaction was confirmed, but updated account data could not be loaded. ${getApiErrorMessage(
            error,
            "Refresh the account history before continuing.",
          )}`,
        );
        setIsError(true);
      }
    } catch (error: unknown) {
      setMessage(
        getApiErrorMessage(error, "The transaction could not be completed."),
      );
      setIsError(true);
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <div className="mx-auto max-w-7xl space-y-6">
      <section>
        <p className="text-sm font-semibold uppercase tracking-[0.16em] text-cyan-700">
          Customer banking
        </p>
        <h2 className="mt-2 text-2xl font-bold capitalize text-[#0b1f3a]">
          {mode === "history" ? "Transaction history" : mode}
        </h2>
        <p className="mt-2 text-slate-600">
          {mode === "history"
            ? "Review transaction history for one of your accounts."
            : mode === "transfer"
              ? "Send money to one of your saved beneficiaries."
              : `Submit a ${mode} for one of your accounts.`}
        </p>
      </section>

      {message && (
        <p
          className={`rounded-lg p-4 text-sm ${
            isError
              ? "border border-red-200 bg-red-50 text-red-700"
              : "border border-green-200 bg-green-50 text-green-800"
          }`}
          role={isError ? "alert" : "status"}
        >
          {message}
        </p>
      )}

      {pageState.status === "loading" && (
        <p className="rounded-xl bg-white p-6 text-slate-600" role="status">
          Loading transaction options...
        </p>
      )}
      {pageState.status === "error" && (
        <p
          className="rounded-xl border border-red-200 bg-red-50 p-6 text-red-700"
          role="alert"
        >
          {pageState.message}
        </p>
      )}
      {pageState.status === "loaded" && pageState.accounts.length === 0 && (
        <p className="rounded-xl border border-slate-200 bg-white p-6 text-slate-600">
          {mode === "history"
            ? "You do not have any active accounts with transaction history."
            : "You need an active account before making a transaction."}
        </p>
      )}
      {pageState.status === "loaded" && pageState.accounts.length > 0 && (
        <>
          {mode !== "history" && (
            <section className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
            <h3 className="font-bold capitalize text-[#0b1f3a]">
              {mode}
            </h3>
            <p className="mt-1 text-sm text-slate-500">
              Current account balance is refreshed from the API.
            </p>
            {selectedAccount && (
                <p className="mt-2 text-sm font-medium text-slate-700">
                  Current balance:{" "}
                  {formatAmount(selectedAccount.balance)}
                </p>
              )}
            <form
              className="mt-4 grid gap-4 md:grid-cols-2"
              onSubmit={(event) => void handleSubmit(event)}
            >
              <label className="text-sm font-medium text-slate-700">
                From account
                <select
                  className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2"
                  onChange={(event) => {
                    setHistoryState({ status: "loading" });
                    setAccountId(event.target.value);
                  }}
                  required
                  value={accountId}
                >
                  {pageState.accounts.map((account) => (
                    <option key={account.id} value={account.id}>
                      {account.accountNumber} — {account.accountType}
                    </option>
                  ))}
                </select>
              </label>
              {mode === "transfer" && (
                <label className="text-sm font-medium text-slate-700">
                  Beneficiary
                  <select
                    className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2"
                    onChange={(event) => setBeneficiaryId(event.target.value)}
                    required
                    value={beneficiaryId}
                  >
                    <option value="">Select a saved beneficiary</option>
                    {pageState.beneficiaries.map((beneficiary) => (
                      <option key={beneficiary.id} value={beneficiary.id}>
                        {beneficiary.nickname} — {beneficiary.accountNumber}
                      </option>
                    ))}
                  </select>
                  {pageState.beneficiaries.length === 0 && (
                    <span className="mt-1 block text-xs text-amber-800">
                      Add a beneficiary before making a transfer.
                    </span>
                  )}
                </label>
              )}
              <label className="text-sm font-medium text-slate-700">
                Amount
                <input
                  className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2"
                  inputMode="decimal"
                  onChange={(event) => setAmount(event.target.value)}
                  placeholder="0.00"
                  required
                  value={amount}
                />
              </label>
              <button
                className="rounded-lg bg-[#0b1f3a] px-4 py-2 font-semibold text-white hover:bg-[#123258] disabled:cursor-not-allowed disabled:opacity-50 md:col-span-2"
                disabled={
                  isSubmitting ||
                  (                  mode === "transfer" &&
                    pageState.beneficiaries.length === 0)
                }
                type="submit"
              >
                {isSubmitting ? "Submitting..." : "Review and submit"}
              </button>
            </form>
            </section>
          )}

          {mode === "history" && (
            <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
            <div className="flex flex-col gap-3 border-b border-slate-100 px-5 py-4 sm:flex-row sm:items-center sm:justify-between">
              <div>
                <h3 className="font-bold text-[#0b1f3a]">
                  Transaction history
                </h3>
                <p className="text-sm text-slate-500">
                  History for the selected account
                </p>
              </div>
              <label className="text-sm font-medium text-slate-700">
                Account
                <select
                  className="ml-2 rounded-lg border border-slate-300 px-3 py-2"
                  onChange={(event) => {
                    setHistoryState({ status: "loading" });
                    setAccountId(event.target.value);
                  }}
                  value={accountId}
                >
                  {pageState.accounts.map((account) => (
                    <option key={account.id} value={account.id}>
                      {account.accountNumber}
                    </option>
                  ))}
                </select>
              </label>
            </div>
            {historyState.status === "loading" && (
              <p className="p-6 text-slate-600" role="status">
                Loading transaction history...
              </p>
            )}
            {historyState.status === "error" && (
              <p className="p-6 text-red-700" role="alert">
                {historyState.message}
              </p>
            )}
            {historyState.status === "loaded" &&
              historyState.transactions.length === 0 && (
                <p className="p-6 text-slate-600">
                  No transactions for this account.
                </p>
              )}
            {historyState.status === "loaded" &&
              historyState.transactions.length > 0 && (
                <div className="overflow-x-auto">
                  <table className="min-w-[1040px] w-full text-left text-sm">
                    <thead className="bg-slate-50 text-xs uppercase text-slate-500">
                      <tr>
                        <th className="px-4 py-3">Transaction ID</th>
                        <th className="px-4 py-3">Account ID</th>
                        <th className="px-4 py-3">Type</th>
                        <th className="px-4 py-3 text-right">Amount</th>
                        <th className="px-4 py-3 text-right">Balance before</th>
                        <th className="px-4 py-3 text-right">Balance after</th>
                        <th className="px-4 py-3">Date</th>
                        <th className="px-4 py-3">Reference</th>
                      </tr>
                    </thead>
                    <tbody>
                      {historyState.transactions.map((transaction) => (
                        <tr
                          className="border-t border-slate-100"
                          key={transaction.id}
                        >
                          <td className="px-4 py-3 font-medium">
                            {transaction.id}
                          </td>
                          <td className="px-4 py-3">{transaction.accountId}</td>
                          <td className="px-4 py-3">
                            {transaction.transactionType}
                          </td>
                          <td className="px-4 py-3 text-right">
                            {formatAmount(transaction.amount)}
                          </td>
                          <td className="px-4 py-3 text-right">
                            {formatAmount(transaction.balanceBefore)}
                          </td>
                          <td className="px-4 py-3 text-right">
                            {formatAmount(transaction.balanceAfter)}
                          </td>
                          <td className="whitespace-nowrap px-4 py-3">
                            {formatDate(transaction.createdAt)}
                          </td>
                          <td className="px-4 py-3 font-mono text-xs">
                            {transaction.referenceNumber}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </section>
          )}
        </>
      )}
    </div>
  );
}

export default TransactionsPage;
