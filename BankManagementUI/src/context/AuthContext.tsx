import {
  useCallback,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from "react";
import { useNavigate } from "react-router-dom";
import { AuthContext, type AuthContextValue } from "./authContextValue";
import {
  AUTH_UNAUTHORIZED_EVENT,
  clearAuthSession,
  getAuthRole,
  readAuthSession,
  saveAuthSession,
} from "../services/authStorage";
import type {
  AuthResponse,
  AuthSession,
} from "../types/auth";

interface AuthProviderProps {
  children: ReactNode;
}

export function AuthProvider({ children }: AuthProviderProps) {
  const navigate = useNavigate();
  const [session, setSession] = useState<AuthSession | null>(() =>
    readAuthSession(),
  );
  const isLoading = false;

  const login = useCallback((response: AuthResponse) => {
    const newSession: AuthSession = {
      token: response.token,
      expiresAt: response.expiresAt,
      user: {
        email: response.email,
        fullName: response.fullName,
        customerId: response.customerId,
      },
    };

    saveAuthSession(newSession);
    setSession(newSession);
  }, []);

  const logout = useCallback(() => {
    clearAuthSession();
    setSession(null);
    navigate("/login", { replace: true });
  }, [navigate]);

  useEffect(() => {
    if (!session) {
      return;
    }

    function handleUnauthorized() {
      clearAuthSession();
      setSession(null);

      if (window.location.pathname !== "/login") {
        navigate("/login", { replace: true });
      }
    }

    window.addEventListener(AUTH_UNAUTHORIZED_EVENT, handleUnauthorized);
    return () =>
      window.removeEventListener(AUTH_UNAUTHORIZED_EVENT, handleUnauthorized);
  }, [navigate, session]);

  const value = useMemo<AuthContextValue>(
    () => ({
      user: session?.user ?? null,
      token: session?.token ?? null,
      role: session ? getAuthRole(session.token) : null,
      isAuthenticated: session !== null,
      isLoading,
      login,
      logout,
    }),
    [isLoading, login, logout, session],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
