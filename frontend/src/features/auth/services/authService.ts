import { apiRequest, refreshAccessToken } from "../../../services/api/apiClient";
import { tokenStore } from "../tokenStore";
import type {
  AuthResponse,
  CurrentUser,
  LoginRequest,
} from "../types";

export async function login(
  credentials: LoginRequest,
): Promise<AuthResponse> {
  const result = await apiRequest<AuthResponse>(
    "/api/auth/login",
    {
      method: "POST",
      body: JSON.stringify(credentials),
    },
  );

  tokenStore.set(result.accessToken);

  return result;
}

export async function logout(): Promise<void> {
  try {
    await apiRequest<void>("/api/auth/logout", {
      method: "POST",
    });
  } finally {
    tokenStore.clear();
  }
}

export async function getCurrentUser(): Promise<CurrentUser> {
  return apiRequest<CurrentUser>("/api/auth/me", {
    method: "GET",
    authenticated: true,
  });
}

export async function restoreSession(): Promise<boolean> {
  return refreshAccessToken();
}
