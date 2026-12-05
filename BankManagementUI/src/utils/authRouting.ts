import type { AuthRole } from "../types/auth";

export function getRoleHome(role: AuthRole | null): string {
  if (role === "Admin") {
    return "/dashboard";
  }
  if (role === "Customer") {
    return "/customer-dashboard";
  }
  return "/unauthorized";
}
