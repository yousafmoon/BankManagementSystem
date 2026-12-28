import { useState } from "react";
import { Outlet, useLocation } from "react-router-dom";
import DashboardHeader from "./DashboardHeader";
import DashboardSidebar from "./DashboardSidebar";

const pageTitles: Record<string, string> = {
  "/dashboard": "Dashboard",
  "/customer-dashboard": "Customer Dashboard",
  "/profile": "My Profile",
  "/customers": "Customers",
  "/accounts": "Bank Accounts",
  "/open-account": "Open Account",
  "/deposits": "Deposits",
  "/withdrawals": "Withdrawals",
  "/transfer": "Transfer Money",
  "/transaction-history": "Transaction History",
  "/admin-transactions": "Transactions",
  "/beneficiaries": "Beneficiaries",
  "/ai-assistant": "AI Assistant",
};

function DashboardLayout() {
  const [isSidebarOpen, setIsSidebarOpen] = useState(false);
  const { pathname } = useLocation();

  return (
    <div className="min-h-screen bg-slate-100 md:flex">
      <DashboardSidebar
        isOpen={isSidebarOpen}
        onClose={() => setIsSidebarOpen(false)}
      />
      <div className="min-w-0 flex-1">
        <DashboardHeader
          onMenuToggle={() => setIsSidebarOpen((isOpen) => !isOpen)}
          title={pageTitles[pathname] ?? "Dashboard"}
        />
        <main className="p-4 sm:p-6 lg:p-8">
          <Outlet />
        </main>
      </div>
    </div>
  );
}

export default DashboardLayout;
