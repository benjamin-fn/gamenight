import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { request } from '../api/client.js';

const AuthContext = createContext(null);
const STORAGE_KEY = 'gamenight.session';

function loadSession() {
  try {
    const session = JSON.parse(localStorage.getItem(STORAGE_KEY));
    return session && new Date(session.expiresAt) > new Date() ? session : null;
  } catch {
    return null;
  }
}

/**
 * Holds the logged in user and their JWT.
 *
 * The token is kept in localStorage, so a reload does not log the user out. The trade-off is that a script
 * injected into the page could read it. React escapes all text it renders, and the nginx config has a
 * Content-Security-Policy that blocks foreign scripts.
 */
export function AuthProvider({ children }) {
  const [session, setSession] = useState(loadSession);

  const logout = useCallback(() => {
    localStorage.removeItem(STORAGE_KEY);
    setSession(null);
  }, []);

  const authenticate = useCallback(async (mode, credentials) => {
    const result = await request(`/auth/${mode}`, { method: 'POST', body: credentials });
    localStorage.setItem(STORAGE_KEY, JSON.stringify(result));
    setSession(result);
  }, []);

  // There are no refresh tokens, so go to the login page when the token runs out instead of letting the
  // next click fail.
  useEffect(() => {
    if (!session) return undefined;
    const timer = setTimeout(logout, new Date(session.expiresAt) - Date.now());
    return () => clearTimeout(timer);
  }, [session, logout]);

  const token = session?.token;
  const api = useCallback(
    async (path, options) => {
      try {
        return await request(path, { ...options, token });
      } catch (error) {
        if (error.status === 401) logout();
        throw error;
      }
    },
    [token, logout],
  );

  const value = useMemo(
    () => ({ user: session?.user ?? null, token, api, authenticate, logout }),
    [session, token, api, authenticate, logout],
  );
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export const useAuth = () => useContext(AuthContext);
