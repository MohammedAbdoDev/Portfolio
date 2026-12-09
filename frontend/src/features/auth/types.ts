export interface LoginRequest {
  email: string;
  password: string;
}

export interface AuthResponse {
  userId: string;
  email: string;
  roles: string[];
  accessToken: string;
  accessTokenExpiresAtUtc: string;
}

export interface CurrentUser {
  userId: string;
  email: string;
  roles: string[];
}
