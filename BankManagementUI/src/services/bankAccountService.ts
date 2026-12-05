import api from "./api";
import type { BankAccountResponse } from "../types/bankAccount";

export async function getMyBankAccounts(
  signal?: AbortSignal,
): Promise<BankAccountResponse[]> {
  const response = await api.get<BankAccountResponse[]>("/BankAccounts", {
    signal,
  });
  return response.data;
}

export async function getBankAccount(
  accountId: number,
  signal?: AbortSignal,
): Promise<BankAccountResponse> {
  const response = await api.get<BankAccountResponse>(
    `/BankAccounts/${accountId}`,
    { signal },
  );
  return response.data;
}

export async function closeBankAccount(accountId: number): Promise<void> {
  await api.delete(`/BankAccounts/${accountId}`);
}
