import type { DashboardMetricState } from "../../types/dashboard";
import { formatAmount } from "../../utils/formatting";

interface StatisticsCardProps {
  title: string;
  state: DashboardMetricState;
  marker: string;
}

function StatisticsCard({ title, state, marker }: StatisticsCardProps) {
  const value =
    state.status === "available"
      ? state.format === "amount"
        ? formatAmount(state.value)
        : state.value.toLocaleString()
      : state.status === "loading"
        ? "Loading..."
        : state.status === "error"
          ? "Unable to load"
          : "";

  return (
    <section className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm shadow-slate-200/50 sm:p-6">
      <div className="flex items-start justify-between gap-4">
        <div>
          <h2 className="text-sm font-semibold text-slate-600">{title}</h2>
          <p className="mt-4 text-3xl font-bold tracking-tight text-[#0b1f3a]">
            {value}
          </p>
        </div>
        <span
          aria-hidden="true"
          className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-cyan-50 text-sm font-bold text-cyan-800"
        >
          {marker}
        </span>
      </div>
      <p
        className={`mt-4 min-h-10 text-sm leading-5 ${
          state.status === "error" ? "text-red-700" : "text-slate-500"
        }`}
        role={
          state.status === "error"
            ? "alert"
            : state.status === "loading"
              ? "status"
              : undefined
        }
      >
        {state.description}
      </p>
    </section>
  );
}

export default StatisticsCard;
