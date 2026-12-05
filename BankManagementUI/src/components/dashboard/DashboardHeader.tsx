import { useAuth } from "../../context/useAuth";

interface DashboardHeaderProps {
  title: string;
  onMenuToggle: () => void;
}

function DashboardHeader({ title, onMenuToggle }: DashboardHeaderProps) {
  const { user, logout } = useAuth();

  return (
    <header className="flex min-h-24 items-center justify-between gap-4 border-b border-slate-200 bg-white px-4 py-4 sm:px-6 lg:px-8">
      <div className="flex min-w-0 items-center gap-3">
        <button
          aria-label="Open navigation menu"
          className="flex h-10 w-10 shrink-0 flex-col items-center justify-center gap-1.5 rounded-lg border border-slate-200 text-slate-700 hover:bg-slate-50 md:hidden"
          onClick={onMenuToggle}
          type="button"
        >
          <span className="h-0.5 w-4 bg-current" />
          <span className="h-0.5 w-4 bg-current" />
          <span className="h-0.5 w-4 bg-current" />
        </button>
        <div className="min-w-0">
          <h1 className="truncate text-xl font-bold text-[#0b1f3a] sm:text-2xl">
            {title}
          </h1>
          <p className="mt-1 truncate text-sm text-slate-600">
            Welcome, <span className="font-semibold">{user?.fullName}</span>
          </p>
          <p className="truncate text-xs text-slate-500">{user?.email}</p>
        </div>
      </div>

      <button
        className="shrink-0 rounded-lg border border-slate-200 px-3 py-2 text-sm font-semibold text-slate-700 transition hover:border-slate-300 hover:bg-slate-50 focus:outline-none focus:ring-4 focus:ring-slate-200 sm:px-4"
        onClick={logout}
        type="button"
      >
        <span className="hidden sm:inline">Log out</span>
        <span className="sm:hidden">Exit</span>
      </button>
    </header>
  );
}

export default DashboardHeader;
