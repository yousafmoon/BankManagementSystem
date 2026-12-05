export interface LoginRequest {
  email: string;
  password: string;
}

export interface AuthResponse {
  token: string;
  expiresAt: string;
  email: string;
  fullName: string;
  customerId: number | null;
}

export type AuthRole = "Admin" | "Customer";

export interface AuthenticatedUser {
  email: string;
  fullName: string;
  customerId: number | null;
}

export interface AuthSession {
  token: string;
  expiresAt: string;
  user: AuthenticatedUser;
}
