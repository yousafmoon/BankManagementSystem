export interface AdminDashboardSummaryResponse {
  totalCustomers: number;
  totalBankAccounts: number;
  totalDeposits: number;
  totalWithdrawals: number;
}

export interface AdminRecentTransactionResponse {
  transactionId: number;
  accountNumber: string | null;
  transactionType: string;
  amount: number;
  transactionDate: string;
}

export type DashboardMetricState =
  | { status: "loading"; description: string }
  | {
      status: "available";
      value: number;
      format: "count" | "amount";
      description: string;
    }
  | { status: "error"; description: string };

export type RecentTransactionsState =
  | { status: "loading" }
  | { status: "error"; message: string }
  | { status: "empty" }
  | {
      status: "loaded";
      transactions: AdminRecentTransactionResponse[];
    };
