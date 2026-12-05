import axios from "axios";
import { useEffect, useState } from "react";
import RecentTransactions from "../../components/dashboard/RecentTransactions";
import StatisticsCard from "../../components/dashboard/StatisticsCard";
import {
  getDashboardSummary,
  getRecentTransactions,
} from "../../services/dashboardService";
import type {
  AdminDashboardSummaryResponse,
  DashboardMetricState,
  RecentTransactionsState,
} from "../../types/dashboard";

type DashboardSummaryState =
  | { status: "loading" }
  | { status: "loaded"; summary: AdminDashboardSummaryResponse }
  | { status: "error"; message: string };

function getDashboardError(error: unknown): string {
  if (axios.isAxiosError(error)) {
    if (error.response?.status === 403) {
      return "Your account is not authorized to access the Admin Dashboard.";
    }

    if (!error.response) {
      if (error.code === "ECONNABORTED" || error.code === "ETIMEDOUT") {
        return "The dashboard request timed out. Please try again.";
      }

      return "The dashboard service could not be reached. Check the API connection and try again.";
    }

    if (error.response.status === 404) {
      return "The dashboard endpoint was not found. Please contact support.";
    }

    if (error.response.status >= 500) {
      return "The dashboard service is temporarily unavailable. Please try again later.";
    }
  }

  return "Dashboard data could not be loaded. Please try again later.";
}

function Dashboard() {
  const [summaryState, setSummaryState] = useState<DashboardSummaryState>({
    status: "loading",
  });
  const [transactionsState, setTransactionsState] =
    useState<RecentTransactionsState>({ status: "loading" });

  useEffect(() => {
    const controller = new AbortController();

    getDashboardSummary(controller.signal)
      .then((summary) => {
        setSummaryState({ status: "loaded", summary });
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setSummaryState({
            status: "error",
            message: getDashboardError(error),
          });
        }
      });

    getRecentTransactions(controller.signal)
      .then((transactions) => {
        if (controller.signal.aborted) {
          return;
        }

        setTransactionsState(
          transactions.length === 0
            ? { status: "empty" }
            : { status: "loaded", transactions },
        );
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setTransactionsState({
            status: "error",
            message: getDashboardError(error),
          });
        }
      });

    return () => controller.abort();
  }, []);

  function getMetric(
    key: keyof AdminDashboardSummaryResponse,
    format: "count" | "amount",
    description: string,
  ): DashboardMetricState {
    if (summaryState.status === "loading") {
      return { status: "loading", description: "Loading dashboard data." };
    }

    if (summaryState.status === "error") {
      return { status: "error", description: summaryState.message };
    }

    return {
      status: "available",
      value: summaryState.summary[key],
      format,
      description,
    };
  }

  return (
    <div className="mx-auto max-w-7xl space-y-8">
      <section>
        <p className="text-sm font-semibold uppercase tracking-[0.16em] text-cyan-700">
          Overview
        </p>
        <h2 className="mt-2 text-2xl font-bold text-[#0b1f3a]">
          Banking summary
        </h2>
        <p className="mt-2 text-slate-600">
          Key figures from the Admin dashboard.
        </p>
      </section>

      <section
        aria-label="Banking statistics"
        className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4"
      >
        <StatisticsCard
          marker="CU"
          state={getMetric(
            "totalCustomers",
            "count",
            "Total registered customers.",
          )}
          title="Total Customers"
        />
        <StatisticsCard
          marker="AC"
          state={getMetric(
            "totalBankAccounts",
            "count",
            "Active bank accounts.",
          )}
          title="Active Bank Accounts"
        />
        <StatisticsCard
          marker="DP"
          state={getMetric(
            "totalDeposits",
            "amount",
            "Total deposits recorded.",
          )}
          title="Total Deposits"
        />
        <StatisticsCard
          marker="WD"
          state={getMetric(
            "totalWithdrawals",
            "amount",
            "Total withdrawals recorded.",
          )}
          title="Total Withdrawals"
        />
      </section>

      <RecentTransactions state={transactionsState} />
    </div>
  );
}

export default Dashboard;
