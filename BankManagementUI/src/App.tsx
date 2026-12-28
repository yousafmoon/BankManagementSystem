import { BrowserRouter, Navigate, Route, Routes } from "react-router-dom";
import { AuthProvider } from "./context/AuthContext";
import { ProtectedRoute } from "./components/ProtectedRoute";
import { RequireRole } from "./components/RequireRole";
import DashboardLayout from "./components/dashboard/DashboardLayout";
import { useAuth } from "./context/useAuth";
import Dashboard from "./pages/dashboard/Dashboard";
import CustomerDashboard from "./pages/dashboard/CustomerDashboard";
import Login from "./pages/auth/Login";
import AccountsPage from "./pages/accounts/AccountsPage";
import OpenAccountPage from "./pages/accounts/OpenAccountPage";
import TransactionsPage from "./pages/transactions/TransactionsPage";
import AdminTransactionsPage from "./pages/transactions/AdminTransactionsPage";
import BeneficiariesPage from "./pages/beneficiaries/BeneficiariesPage";
import CustomersPage from "./pages/customers/CustomersPage";
import MyProfilePage from "./pages/customers/MyProfilePage";
import AIAssistantPage from "./pages/assistant/AIAssistantPage";
import NotFoundPage from "./pages/NotFoundPage";
import UnauthorizedPage from "./pages/UnauthorizedPage";
import { getRoleHome } from "./utils/authRouting";

function HomeRedirect() {
  const { isAuthenticated, isLoading, role } = useAuth();

  if (isLoading) {
    return (
      <main className="flex min-h-screen items-center justify-center bg-slate-100 px-4 text-slate-700">
        Restoring your session...
      </main>
    );
  }

  return (
    <Navigate
      to={isAuthenticated ? getRoleHome(role) : "/login"}
      replace
    />
  );
}

function LoginRoute() {
  const { isAuthenticated, isLoading, role } = useAuth();

  if (isLoading) {
    return (
      <main className="flex min-h-screen items-center justify-center bg-slate-100 px-4 text-slate-700">
        Restoring your session...
      </main>
    );
  }

  return isAuthenticated ? (
    <Navigate to={getRoleHome(role)} replace />
  ) : (
    <Login />
  );
}

function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          <Route path="/" element={<HomeRedirect />} />
          <Route path="/login" element={<LoginRoute />} />
          <Route
            element={
              <ProtectedRoute>
                <DashboardLayout />
              </ProtectedRoute>
            }
          >
            <Route
              path="/dashboard"
              element={
                <RequireRole role="Admin">
                  <Dashboard />
                </RequireRole>
              }
            />
            <Route
              path="/customer-dashboard"
              element={
                <RequireRole role="Customer">
                  <CustomerDashboard />
                </RequireRole>
              }
            />
            <Route
              path="/accounts"
              element={
                <RequireRole role="Customer">
                  <AccountsPage />
                </RequireRole>
              }
            />
            <Route
              path="/profile"
              element={
                <RequireRole role="Customer">
                  <MyProfilePage />
                </RequireRole>
              }
            />
            <Route
              path="/open-account"
              element={
                <RequireRole role="Customer">
                  <OpenAccountPage />
                </RequireRole>
              }
            />
            <Route
              path="/deposits"
              element={
                <RequireRole role="Customer">
                  <TransactionsPage mode="deposit" />
                </RequireRole>
              }
            />
            <Route
              path="/withdrawals"
              element={
                <RequireRole role="Customer">
                  <TransactionsPage mode="withdraw" />
                </RequireRole>
              }
            />
            <Route
              path="/transfer"
              element={
                <RequireRole role="Customer">
                  <TransactionsPage mode="transfer" />
                </RequireRole>
              }
            />
            <Route
              path="/transaction-history"
              element={
                <RequireRole role="Customer">
                  <TransactionsPage mode="history" />
                </RequireRole>
              }
            />
            <Route
              path="/admin-transactions"
              element={
                <RequireRole role="Admin">
                  <AdminTransactionsPage />
                </RequireRole>
              }
            />
            <Route
              path="/transactions"
              element={<Navigate to="/transaction-history" replace />}
            />
            <Route
              path="/beneficiaries"
              element={
                <RequireRole role="Customer">
                  <BeneficiariesPage />
                </RequireRole>
              }
            />
            <Route path="/ai-assistant" element={<AIAssistantPage />} />
            <Route
              path="/customers"
              element={
                <RequireRole role="Admin">
                  <CustomersPage />
                </RequireRole>
              }
            />
            <Route path="/unauthorized" element={<UnauthorizedPage />} />
          </Route>
          <Route path="*" element={<NotFoundPage />} />
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  );
}

export default App;
