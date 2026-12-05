import type { ReactNode } from "react";
import { Navigate } from "react-router-dom";
import { useAuth } from "../context/useAuth";
import type { AuthRole } from "../types/auth";
import { getRoleHome } from "../utils/authRouting";

interface RequireRoleProps {
  role: AuthRole;
  children: ReactNode;
}

export function RequireRole({ role, children }: RequireRoleProps) {
  const { role: currentRole } = useAuth();

  if (currentRole !== role) {
    return <Navigate to={getRoleHome(currentRole)} replace />;
  }

  return children;
}
