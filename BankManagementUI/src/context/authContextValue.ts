import { createContext } from "react";
import type {
  AuthResponse,
  AuthenticatedUser,
  AuthRole,
} from "../types/auth";

export interface AuthContextValue {
  user: AuthenticatedUser | null;
  token: string | null;
  role: AuthRole | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  login: (response: AuthResponse) => void;
  logout: () => void;
}

export const AuthContext = createContext<AuthContextValue | undefined>(
  undefined,
);
