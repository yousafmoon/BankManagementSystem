import { useCallback, useEffect, useState } from "react";
import type { BankAccountResponse } from "../../types/bankAccount";
import { closeBankAccount, getBankAccount, getMyBankAccounts } from "../../services/bankAccountService";
import { getApiErrorMessage } from "../../services/apiErrors";
import { formatAmount, formatDate } from "../../utils/formatting";

type AccountsState =
  | { status: "loading" }
  | { status: "error"; message: string }
  | { status: "loaded"; accounts: BankAccountResponse[] };

type AccountDetailState =
  | { status: "loading" }
  | { status: "error"; message: string }
  | { status: "loaded"; account: BankAccountResponse };

function AccountsPage() {
  const [state, setState] = useState<AccountsState>({ status: "loading" });
  const [selectedAccountId, setSelectedAccountId] = useState<number | null>(
    null,
  );
  const [detailState, setDetailState] = useState<AccountDetailState | null>(
    null,
  );
  const [closingAccountId, setClosingAccountId] = useState<number | null>(
    null,
  );
  const [message, setMessage] = useState("");

  const loadAccounts = useCallback(async (signal?: AbortSignal) => {
    try {
      const accounts = await getMyBankAccounts(signal);
      setState({ status: "loaded", accounts });
    } catch (error: unknown) {
      if (!signal?.aborted) {
        setState({
          status: "error",
          message: getApiErrorMessage(
            error,
            "Your bank accounts could not be loaded.",
          ),
        });
      }
    }
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    void Promise.resolve().then(() => loadAccounts(controller.signal));
    return () => controller.abort();
  }, [loadAccounts]);

  useEffect(() => {
    if (selectedAccountId === null) {
      return;
    }

    const controller = new AbortController();
    getBankAccount(selectedAccountId, controller.signal)
      .then((account) => {
        if (!controller.signal.aborted) {
          setDetailState({ status: "loaded", account });
        }
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setDetailState({
            status: "error",
            message: getApiErrorMessage(
              error,
              "The account details could not be loaded.",
            ),
          });
        }
      });

    return () => controller.abort();
  }, [selectedAccountId]);

  async function handleCloseAccount(account: BankAccountResponse) {
    const confirmed = window.confirm(
      `Close account ${account.accountNumber}? This action deactivates the account.`,
    );
    if (!confirmed) {
      return;
    }

    setClosingAccountId(account.id);
    setMessage("");
    try {
      await closeBankAccount(account.id);
      setMessage("The account was closed.");
      setSelectedAccountId(null);
      await loadAccounts();
    } catch (error: unknown) {
      setMessage(
        getApiErrorMessage(error, "The account could not be closed."),
      );
    } finally {
      setClosingAccountId(null);
    }
  }

  return (
    <div className="mx-auto max-w-7xl space-y-6">
      <section>
        <p className="text-sm font-semibold uppercase tracking-[0.16em] text-cyan-700">
          Customer banking
        </p>
        <h2 className="mt-2 text-2xl font-bold text-[#0b1f3a]">
          Bank accounts
        </h2>
        <p className="mt-2 text-slate-600">
          View and manage bank accounts associated with your authenticated
          customer profile.
        </p>
      </section>

      <aside className="rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-900">
        Opening a bank account is unavailable from the frontend: the backend
        currently requires a customer ID in the create request instead of
        deriving it solely from the authenticated JWT.
      </aside>

      {message && (
        <p
          className={`rounded-lg p-4 text-sm ${
            message.startsWith("The account was")
              ? "border border-green-200 bg-green-50 text-green-800"
              : "border border-red-200 bg-red-50 text-red-700"
          }`}
          role="status"
        >
          {message}
        </p>
      )}

      {state.status === "loading" && (
        <p className="rounded-xl bg-white p-6 text-slate-600" role="status">
          Loading your accounts...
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
      {state.status === "loaded" && state.accounts.length === 0 && (
        <p className="rounded-xl border border-slate-200 bg-white p-6 text-slate-600">
          You do not have any active bank accounts.
        </p>
      )}
      {state.status === "loaded" && state.accounts.length > 0 && (
        <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
          <div className="overflow-x-auto">
            <table className="min-w-[700px] w-full text-left text-sm">
              <thead className="bg-slate-50 text-xs uppercase text-slate-500">
                <tr>
                  <th className="px-4 py-3">Account number</th>
                  <th className="px-4 py-3">Type</th>
                  <th className="px-4 py-3 text-right">Balance</th>
                  <th className="px-4 py-3">Status</th>
                  <th className="px-4 py-3">Created</th>
                  <th className="px-4 py-3">Actions</th>
                </tr>
              </thead>
              <tbody>
                {state.accounts.map((account) => (
                  <tr className="border-t border-slate-100" key={account.id}>
                    <td className="whitespace-nowrap px-4 py-4 font-medium text-slate-900">
                      {account.accountNumber}
                    </td>
                    <td className="px-4 py-4 text-slate-600">
                      {account.accountType}
                    </td>
                    <td className="whitespace-nowrap px-4 py-4 text-right text-slate-900">
                      {formatAmount(account.balance)}
                    </td>
                    <td className="px-4 py-4 text-slate-600">
                      {account.isActive ? "Active" : "Closed"}
                    </td>
                    <td className="whitespace-nowrap px-4 py-4 text-slate-600">
                      {formatDate(account.createdAt)}
                    </td>
                    <td className="space-x-3 whitespace-nowrap px-4 py-4">
                      <button
                        className="font-semibold text-cyan-800 hover:text-cyan-950"
                        onClick={() =>
                          {
                            setDetailState(null);
                            setSelectedAccountId((current) =>
                              current === account.id ? null : account.id,
                            );
                          }
                        }
                        type="button"
                      >
                        Details
                      </button>
                      <button
                        className="font-semibold text-red-700 hover:text-red-900 disabled:opacity-50"
                        disabled={closingAccountId !== null}
                        onClick={() => void handleCloseAccount(account)}
                        type="button"
                      >
                        {closingAccountId === account.id
                          ? "Closing..."
                          : "Close"}
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}

      {selectedAccountId !== null && (
        <section className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
          <h3 className="font-bold text-[#0b1f3a]">Account details</h3>
          {!detailState && (
            <p className="mt-3 text-slate-600" role="status">
              Loading account details...
            </p>
          )}
          {detailState?.status === "error" && (
            <p className="mt-3 text-red-700" role="alert">
              {detailState.message}
            </p>
          )}
          {detailState?.status === "loaded" && (
            <dl className="mt-4 grid gap-3 text-sm sm:grid-cols-2">
              <div>
                <dt className="text-slate-500">Account number</dt>
                <dd className="font-medium text-slate-900">
                  {detailState.account.accountNumber}
                </dd>
              </div>
              <div>
                <dt className="text-slate-500">Account type</dt>
                <dd className="font-medium text-slate-900">
                  {detailState.account.accountType}
                </dd>
              </div>
              <div>
                <dt className="text-slate-500">Balance</dt>
                <dd className="font-medium text-slate-900">
                  {formatAmount(detailState.account.balance)}
                </dd>
              </div>
              <div>
                <dt className="text-slate-500">Created</dt>
                <dd className="font-medium text-slate-900">
                  {formatDate(detailState.account.createdAt)}
                </dd>
              </div>
            </dl>
          )}
        </section>
      )}
    </div>
  );
}

export default AccountsPage;
