import type { AuthRole, AuthSession } from "../types/auth";

export const AUTH_SESSION_STORAGE_KEY = "bms.authSession";
export const AUTH_UNAUTHORIZED_EVENT = "bms:unauthorized";
const roleClaimUri =
  "http://schemas.microsoft.com/ws/2008/06/identity/claims/role";

export function getAuthRole(token: string): AuthRole | null {
  const payload = token.split(".")[1];

  if (!payload) {
    return null;
  }

  const base64 = payload.replace(/-/g, "+").replace(/_/g, "/");
  const paddedBase64 = base64.padEnd(Math.ceil(base64.length / 4) * 4, "=");
  let claims: unknown;

  try {
    claims = JSON.parse(atob(paddedBase64));
  } catch (error: unknown) {
    if (error instanceof SyntaxError || error instanceof DOMException) {
      return null;
    }

    throw error;
  }

  if (typeof claims !== "object" || claims === null) {
    return null;
  }

  const tokenClaims = claims as Record<string, unknown>;
  const roleClaim =
    tokenClaims.role ?? tokenClaims.roles ?? tokenClaims[roleClaimUri];
  const roles =
    typeof roleClaim === "string"
      ? [roleClaim]
      : Array.isArray(roleClaim)
        ? roleClaim.filter(
            (role): role is string => typeof role === "string",
          )
        : [];

  if (roles.includes("Admin")) {
    return "Admin";
  }

  return roles.includes("Customer") ? "Customer" : null;
}

export function readAuthSession(): AuthSession | null {
  const savedSession = sessionStorage.getItem(AUTH_SESSION_STORAGE_KEY);

  if (!savedSession) {
    return null;
  }

  let session: unknown;

  try {
    session = JSON.parse(savedSession);
  } catch (error: unknown) {
    if (!(error instanceof SyntaxError)) {
      throw error;
    }

    clearAuthSession();
    return null;
  }

  if (!isAuthSession(session) || Date.parse(session.expiresAt) <= Date.now()) {
    clearAuthSession();
    return null;
  }

  return session;
}

export function saveAuthSession(session: AuthSession): void {
  sessionStorage.setItem(AUTH_SESSION_STORAGE_KEY, JSON.stringify(session));
}

export function clearAuthSession(): void {
  sessionStorage.removeItem(AUTH_SESSION_STORAGE_KEY);
}

function isAuthSession(value: unknown): value is AuthSession {
  if (typeof value !== "object" || value === null) {
    return false;
  }

  const candidate = value as Partial<AuthSession>;
  const user = candidate.user;

  return (
    typeof candidate.token === "string" &&
    candidate.token.length > 0 &&
    typeof candidate.expiresAt === "string" &&
    !Number.isNaN(Date.parse(candidate.expiresAt)) &&
    typeof user === "object" &&
    user !== null &&
    typeof user.email === "string" &&
    typeof user.fullName === "string" &&
    (typeof user.customerId === "number" || user.customerId === null)
  );
}
