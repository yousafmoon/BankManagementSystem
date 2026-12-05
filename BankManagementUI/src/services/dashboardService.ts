import api from "./api";
import type {
  AdminDashboardSummaryResponse,
  AdminRecentTransactionResponse,
} from "../types/dashboard";

export async function getDashboardSummary(
  signal: AbortSignal,
): Promise<AdminDashboardSummaryResponse> {
  const response = await api.get<AdminDashboardSummaryResponse>(
    "/Admin/dashboard/summary",
    { signal },
  );
  return response.data;
}

export async function getRecentTransactions(
  signal: AbortSignal,
): Promise<AdminRecentTransactionResponse[]> {
  const response = await api.get<AdminRecentTransactionResponse[]>(
    "/Admin/dashboard/recent-transactions",
    { signal },
  );
  return response.data;
}
