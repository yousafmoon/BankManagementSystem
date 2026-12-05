export interface BankTransactionResponse {
  id: number;
  accountId: number;
  transactionType: string;
  amount: number;
  balanceBefore: number;
  balanceAfter: number;
  referenceNumber: string;
  createdAt: string;
}

export interface TransactionAmountRequest {
  amount: number;
}

export interface TransferRequest extends TransactionAmountRequest {
  receiverAccountId: number;
}
