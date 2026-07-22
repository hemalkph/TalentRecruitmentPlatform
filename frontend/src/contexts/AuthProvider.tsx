import { useCallback, useEffect, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { authService } from '../services/authService';
import { tokenStorage } from '../services/tokenStorage';
import type { CurrentUser } from '../types/auth';
import { AuthContext } from './authContext';
import type { AuthContextValue, AuthStatus } from './authContext';

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<AuthStatus>('initializing');
  const [user, setUser] = useState<CurrentUser | null>(null);

  // Restore the session on load: if a token is stored, verify it via /me.
  useEffect(() => {
    const token = tokenStorage.get();
    if (!token) {
      setStatus('unauthenticated');
      return;
    }

    authService
      .getCurrentUser(token)
      .then((current) => {
        setUser(current);
        setStatus('authenticated');
      })
      .catch(() => {
        tokenStorage.clear();
        setUser(null);
        setStatus('unauthenticated');
      });
  }, []);

  const establishSession = useCallback(async (accessToken: string) => {
    tokenStorage.set(accessToken);
    const current = await authService.getCurrentUser(accessToken);
    setUser(current);
    setStatus('authenticated');
  }, []);

  const login = useCallback(
    async (email: string, password: string) => {
      const response = await authService.login({ email, password });
      await establishSession(response.accessToken);
    },
    [establishSession],
  );

  const register = useCallback(
    async (fullName: string, email: string, password: string) => {
      const response = await authService.register({ fullName, email, password });
      await establishSession(response.accessToken);
    },
    [establishSession],
  );

  const logout = useCallback(() => {
    tokenStorage.clear();
    setUser(null);
    setStatus('unauthenticated');
  }, []);

  const value = useMemo<AuthContextValue>(
    () => ({ status, user, login, register, logout }),
    [status, user, login, register, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
