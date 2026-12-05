import api from "./api";
import type {
  BankTransactionResponse,
  TransactionAmountRequest,
  TransferRequest,
} from "../types/bankTransaction";

export async function getAccountTransactions(
  accountId: number,
  signal?: AbortSignal,
): Promise<BankTransactionResponse[]> {
  const response = await api.get<BankTransactionResponse[]>(
    `/BankTransactions/account/${accountId}`,
    { signal },
  );
  return response.data;
}

export async function depositToAccount(
  accountId: number,
  request: TransactionAmountRequest,
): Promise<BankTransactionResponse> {
  const response = await api.post<BankTransactionResponse>(
    `/BankTransactions/deposit/${accountId}`,
    request,
  );
  return response.data;
}

export async function withdrawFromAccount(
  accountId: number,
  request: TransactionAmountRequest,
): Promise<BankTransactionResponse> {
  const response = await api.post<BankTransactionResponse>(
    `/BankTransactions/withdraw/${accountId}`,
    request,
  );
  return response.data;
}

export async function transferToAccount(
  senderAccountId: number,
  request: TransferRequest,
): Promise<BankTransactionResponse[]> {
  const response = await api.post<BankTransactionResponse[]>(
    `/BankTransactions/transfer/${senderAccountId}`,
    request,
  );
  return response.data;
}
