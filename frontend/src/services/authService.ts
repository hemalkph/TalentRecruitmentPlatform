import { apiRequest } from './apiClient';
import type {
  AuthResponse,
  CurrentUser,
  LoginRequest,
  RegisterRequest,
} from '../types/auth';

// Reusable authentication API calls. Components/contexts use these rather than
// calling fetch directly.
export const authService = {
  register(payload: RegisterRequest): Promise<AuthResponse> {
    return apiRequest<AuthResponse>('/api/auth/register', {
      method: 'POST',
      body: payload,
    });
  },

  login(payload: LoginRequest): Promise<AuthResponse> {
    return apiRequest<AuthResponse>('/api/auth/login', {
      method: 'POST',
      body: payload,
    });
  },

  getCurrentUser(token: string): Promise<CurrentUser> {
    return apiRequest<CurrentUser>('/api/auth/me', { token });
  },
};
