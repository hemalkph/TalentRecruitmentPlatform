// Shared authentication types, mirroring the backend DTOs.

export interface RegisterRequest {
  fullName: string;
  email: string;
  password: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface AuthenticatedUser {
  id: string;
  email: string;
  fullName: string;
  roles: string[];
}

export interface AuthResponse {
  accessToken: string;
  tokenType: string;
  expiresAtUtc: string;
  user: AuthenticatedUser;
}

export interface CurrentUser {
  id: string;
  email: string;
  fullName: string;
  roles: string[];
  createdAtUtc: string;
}
