import { NavLink } from "react-router-dom";
import { useAuth } from "../../context/useAuth";

interface DashboardSidebarProps {
  isOpen: boolean;
  onClose: () => void;
}

function DashboardSidebar({ isOpen, onClose }: DashboardSidebarProps) {
  const { logout, role } = useAuth();
  const navigationItems =
    role === "Admin"
      ? [
          { label: "Dashboard", to: "/dashboard", marker: "D" },
          { label: "Customers", to: "/customers", marker: "C" },
          { label: "Transactions", to: "/admin-transactions", marker: "T" },
          { label: "AI Assistant", to: "/ai-assistant", marker: "AI" },
        ]
      : role === "Customer"
        ? [
            {
              label: "Customer Dashboard",
              to: "/customer-dashboard",
              marker: "D",
            },
            { label: "My Profile", to: "/profile", marker: "P" },
            { label: "My Accounts", to: "/accounts", marker: "A" },
            { label: "Open Account", to: "/open-account", marker: "O" },
            { label: "Deposits", to: "/deposits", marker: "D" },
            { label: "Withdrawals", to: "/withdrawals", marker: "W" },
            { label: "Transfer Money", to: "/transfer", marker: "T" },
            {
              label: "Transaction History",
              to: "/transaction-history",
              marker: "H",
            },
            { label: "Beneficiaries", to: "/beneficiaries", marker: "B" },
            { label: "AI Assistant", to: "/ai-assistant", marker: "AI" },
          ]
        : [];

  return (
    <>
      {isOpen && (
        <button
          aria-label="Close navigation menu"
          className="fixed inset-0 z-30 bg-slate-950/50 md:hidden"
          onClick={onClose}
          type="button"
        />
      )}

      <aside
        className={`fixed inset-y-0 left-0 z-40 flex w-64 flex-col bg-[#0b1f3a] text-white transition-transform duration-200 md:static md:translate-x-0 ${
          isOpen ? "translate-x-0" : "-translate-x-full"
        }`}
      >
        <div className="flex items-center gap-3 border-b border-white/10 px-6 py-6">
          <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-cyan-400 font-bold text-[#0b1f3a]">
            BM
          </div>
          <div>
            <p className="font-bold tracking-wide">Bank Management</p>
            <p className="mt-0.5 text-xs text-slate-400">
              {role === "Admin" ? "Administration" : "Customer services"}
            </p>
          </div>
        </div>

        <nav
          aria-label="Main navigation"
          className="flex-1 space-y-1 px-3 py-6"
        >
          <p className="mb-3 px-3 text-xs font-semibold uppercase tracking-[0.18em] text-slate-500">
            Workspace
          </p>
          {navigationItems.map((item) => (
            <NavLink
              key={item.to}
              className={({ isActive }) =>
                `flex items-center gap-3 rounded-lg border-l-2 px-3 py-3 text-sm font-medium transition ${
                  isActive
                    ? "border-cyan-300 bg-white/10 text-cyan-200"
                    : "border-transparent text-slate-300 hover:bg-white/5 hover:text-white"
                }`
              }
              end={
                item.to === "/dashboard" || item.to === "/customer-dashboard"
              }
              onClick={onClose}
              to={item.to}
            >
              <span
                aria-hidden="true"
                className="flex h-7 w-7 items-center justify-center rounded-md bg-white/10 text-xs font-bold"
              >
                {item.marker}
              </span>
              {item.label}
            </NavLink>
          ))}
        </nav>

        <div className="border-t border-white/10 p-3">
          <button
            className="flex w-full items-center gap-3 rounded-lg px-3 py-3 text-left text-sm font-medium text-slate-300 transition hover:bg-white/5 hover:text-white focus:outline-none focus:ring-2 focus:ring-cyan-300"
            onClick={logout}
            type="button"
          >
            <span
              aria-hidden="true"
              className="flex h-7 w-7 items-center justify-center rounded-md bg-white/10 text-xs font-bold"
            >
              LO
            </span>
            Logout
          </button>
        </div>
      </aside>
    </>
  );
}

export default DashboardSidebar;
