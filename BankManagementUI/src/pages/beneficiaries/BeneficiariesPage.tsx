import { useCallback, useEffect, useState, type FormEvent } from "react";
import { useAuth } from "../../context/useAuth";
import type { BankAccountResponse } from "../../types/bankAccount";
import type { BeneficiaryResponse } from "../../types/beneficiary";
import { getMyBankAccounts } from "../../services/bankAccountService";
import { getApiErrorMessage } from "../../services/apiErrors";
import {
  addBeneficiary,
  getBeneficiaries,
  getBeneficiary,
  removeBeneficiary,
  updateBeneficiary,
} from "../../services/beneficiaryService";
import { formatDate } from "../../utils/formatting";

type BeneficiaryListState =
  | { status: "loading" }
  | { status: "error"; message: string }
  | {
      status: "loaded";
      beneficiaries: BeneficiaryResponse[];
      accounts: BankAccountResponse[];
    };

type BeneficiaryDetailState =
  | { status: "loading" }
  | { status: "error"; message: string }
  | { status: "loaded"; beneficiary: BeneficiaryResponse };

function BeneficiariesPage() {
  const { user } = useAuth();
  const customerId = user?.customerId ?? null;
  const [state, setState] = useState<BeneficiaryListState>({
    status: "loading",
  });
  const [accountId, setAccountId] = useState("");
  const [nickname, setNickname] = useState("");
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [editingNickname, setEditingNickname] = useState("");
  const [detailState, setDetailState] = useState<BeneficiaryDetailState | null>(
    null,
  );
  const [message, setMessage] = useState("");
  const [isError, setIsError] = useState(false);

  const loadData = useCallback(async (signal?: AbortSignal) => {
    if (customerId === null) {
      setState({
        status: "error",
        message: "Your session does not include a customer profile.",
      });
      return;
    }

    try {
      const [beneficiaries, accounts] = await Promise.all([
        getBeneficiaries(customerId, signal),
        getMyBankAccounts(signal),
      ]);
      if (!signal?.aborted) {
        setState({ status: "loaded", beneficiaries, accounts });
      }
    } catch (error: unknown) {
      if (!signal?.aborted) {
        setState({
          status: "error",
          message: getApiErrorMessage(
            error,
            "Beneficiaries could not be loaded.",
          ),
        });
      }
    }
  }, [customerId]);

  useEffect(() => {
    const controller = new AbortController();
    void Promise.resolve().then(() => loadData(controller.signal));
    return () => controller.abort();
  }, [loadData]);

  async function handleAdd(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage("");
    setIsError(false);
    const parsedAccountId = Number(accountId);

    if (!Number.isInteger(parsedAccountId) || parsedAccountId <= 0) {
      setMessage("Enter a valid beneficiary account ID.");
      setIsError(true);
      return;
    }
    if (!nickname.trim()) {
      setMessage("Enter a nickname for this beneficiary.");
      setIsError(true);
      return;
    }
    if (
      state.status === "loaded" &&
      state.accounts.some((account) => account.id === parsedAccountId)
    ) {
      setMessage("You cannot add your own account as a beneficiary.");
      setIsError(true);
      return;
    }
    if (customerId === null) {
      setMessage("Your session does not include a customer profile.");
      setIsError(true);
      return;
    }

    setIsSubmitting(true);
    try {
      await addBeneficiary(customerId, {
        beneficiaryAccountId: parsedAccountId,
        nickname: nickname.trim(),
      });
      setAccountId("");
      setNickname("");
      setMessage("Beneficiary added successfully.");
      await loadData();
    } catch (error: unknown) {
      setMessage(
        getApiErrorMessage(error, "The beneficiary could not be added."),
      );
      setIsError(true);
    } finally {
      setIsSubmitting(false);
    }
  }

  async function handleUpdate(beneficiaryId: number) {
    if (customerId === null || !editingNickname.trim()) {
      setMessage("Enter a nickname before saving.");
      setIsError(true);
      return;
    }

    setIsSubmitting(true);
    try {
      await updateBeneficiary(customerId, beneficiaryId, {
        nickname: editingNickname.trim(),
      });
      setEditingId(null);
      setMessage("Beneficiary updated successfully.");
      setIsError(false);
      await loadData();
    } catch (error: unknown) {
      setMessage(
        getApiErrorMessage(error, "The beneficiary could not be updated."),
      );
      setIsError(true);
    } finally {
      setIsSubmitting(false);
    }
  }

  async function handleRemove(beneficiary: BeneficiaryResponse) {
    if (customerId === null) {
      return;
    }
    if (
      !window.confirm(
        `Remove ${beneficiary.nickname} from your beneficiaries?`,
      )
    ) {
      return;
    }

    setIsSubmitting(true);
    try {
      await removeBeneficiary(customerId, beneficiary.id);
      setMessage("Beneficiary removed.");
      setIsError(false);
      setDetailState(null);
      await loadData();
    } catch (error: unknown) {
      setMessage(
        getApiErrorMessage(error, "The beneficiary could not be removed."),
      );
      setIsError(true);
    } finally {
      setIsSubmitting(false);
    }
  }

  async function handleDetails(beneficiaryId: number) {
    if (customerId === null) {
      return;
    }
    setDetailState({ status: "loading" });
    try {
      const beneficiary = await getBeneficiary(customerId, beneficiaryId);
      setDetailState({ status: "loaded", beneficiary });
    } catch (error: unknown) {
      setDetailState({
        status: "error",
        message: getApiErrorMessage(
          error,
          "Beneficiary details could not be loaded.",
        ),
      });
    }
  }

  return (
    <div className="mx-auto max-w-7xl space-y-6">
      <section>
        <p className="text-sm font-semibold uppercase tracking-[0.16em] text-cyan-700">
          Customer banking
        </p>
        <h2 className="mt-2 text-2xl font-bold text-[#0b1f3a]">
          Beneficiaries
        </h2>
        <p className="mt-2 text-slate-600">
          Manage accounts you can select as transfer recipients.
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

      <section className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
        <h3 className="font-bold text-[#0b1f3a]">Add a beneficiary</h3>
        <p className="mt-1 text-sm text-slate-500">
          The backend verifies account availability and prevents adding your
          own account.
        </p>
        <form
          className="mt-4 grid gap-4 sm:grid-cols-[1fr_1fr_auto]"
          onSubmit={(event) => void handleAdd(event)}
        >
          <label className="text-sm font-medium text-slate-700">
            Beneficiary account ID
            <input
              className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2"
              inputMode="numeric"
              min="1"
              onChange={(event) => setAccountId(event.target.value)}
              required
              type="number"
              value={accountId}
            />
          </label>
          <label className="text-sm font-medium text-slate-700">
            Nickname
            <input
              className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2"
              maxLength={50}
              onChange={(event) => setNickname(event.target.value)}
              required
              value={nickname}
            />
          </label>
          <button
            className="self-end rounded-lg bg-[#0b1f3a] px-4 py-2 font-semibold text-white hover:bg-[#123258] disabled:opacity-50"
            disabled={isSubmitting || state.status !== "loaded"}
            type="submit"
          >
            {isSubmitting ? "Saving..." : "Add beneficiary"}
          </button>
        </form>
      </section>

      {state.status === "loading" && (
        <p className="rounded-xl bg-white p-6 text-slate-600" role="status">
          Loading beneficiaries...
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
      {state.status === "loaded" && state.beneficiaries.length === 0 && (
        <p className="rounded-xl border border-slate-200 bg-white p-6 text-slate-600">
          You have not added any beneficiaries yet.
        </p>
      )}
      {state.status === "loaded" && state.beneficiaries.length > 0 && (
        <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
          <div className="overflow-x-auto">
            <table className="min-w-[700px] w-full text-left text-sm">
              <thead className="bg-slate-50 text-xs uppercase text-slate-500">
                <tr>
                  <th className="px-4 py-3">Nickname</th>
                  <th className="px-4 py-3">Account number</th>
                  <th className="px-4 py-3">Account type</th>
                  <th className="px-4 py-3">Added</th>
                  <th className="px-4 py-3">Actions</th>
                </tr>
              </thead>
              <tbody>
                {state.beneficiaries.map((beneficiary) => (
                  <tr
                    className="border-t border-slate-100"
                    key={beneficiary.id}
                  >
                    <td className="px-4 py-4 font-medium text-slate-900">
                      {editingId === beneficiary.id ? (
                        <input
                          className="rounded border border-slate-300 px-2 py-1"
                          maxLength={50}
                          onChange={(event) =>
                            setEditingNickname(event.target.value)
                          }
                          value={editingNickname}
                        />
                      ) : (
                        beneficiary.nickname
                      )}
                    </td>
                    <td className="px-4 py-4 text-slate-600">
                      {beneficiary.accountNumber}
                    </td>
                    <td className="px-4 py-4 text-slate-600">
                      {beneficiary.accountType}
                    </td>
                    <td className="whitespace-nowrap px-4 py-4 text-slate-600">
                      {formatDate(beneficiary.createdAt)}
                    </td>
                    <td className="space-x-3 whitespace-nowrap px-4 py-4">
                      <button
                        className="font-semibold text-cyan-800 hover:text-cyan-950"
                        onClick={() => void handleDetails(beneficiary.id)}
                        type="button"
                      >
                        Details
                      </button>
                      {editingId === beneficiary.id ? (
                        <>
                          <button
                            className="font-semibold text-green-800 disabled:opacity-50"
                            disabled={isSubmitting}
                            onClick={() => void handleUpdate(beneficiary.id)}
                            type="button"
                          >
                            Save
                          </button>
                          <button
                            className="font-semibold text-slate-600"
                            onClick={() => setEditingId(null)}
                            type="button"
                          >
                            Cancel
                          </button>
                        </>
                      ) : (
                        <button
                          className="font-semibold text-slate-700"
                          onClick={() => {
                            setEditingId(beneficiary.id);
                            setEditingNickname(beneficiary.nickname);
                          }}
                          type="button"
                        >
                          Edit
                        </button>
                      )}
                      <button
                        className="font-semibold text-red-700 disabled:opacity-50"
                        disabled={isSubmitting}
                        onClick={() => void handleRemove(beneficiary)}
                        type="button"
                      >
                        Remove
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}

      {detailState && (
        <section className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
          <h3 className="font-bold text-[#0b1f3a]">Beneficiary details</h3>
          {detailState.status === "loading" && (
            <p className="mt-3 text-slate-600" role="status">
              Loading details...
            </p>
          )}
          {detailState.status === "error" && (
            <p className="mt-3 text-red-700" role="alert">
              {detailState.message}
            </p>
          )}
          {detailState.status === "loaded" && (
            <dl className="mt-3 grid gap-3 text-sm sm:grid-cols-2">
              <div>
                <dt className="text-slate-500">Nickname</dt>
                <dd className="font-medium">
                  {detailState.beneficiary.nickname}
                </dd>
              </div>
              <div>
                <dt className="text-slate-500">Account number</dt>
                <dd className="font-medium">
                  {detailState.beneficiary.accountNumber}
                </dd>
              </div>
              <div>
                <dt className="text-slate-500">Account type</dt>
                <dd className="font-medium">
                  {detailState.beneficiary.accountType}
                </dd>
              </div>
              <div>
                <dt className="text-slate-500">Status</dt>
                <dd className="font-medium">
                  {detailState.beneficiary.isActive ? "Active" : "Inactive"}
                </dd>
              </div>
            </dl>
          )}
        </section>
      )}
    </div>
  );
}

export default BeneficiariesPage;
