import { createContext, useContext, useEffect, useState } from 'react';
import { jwtDecode } from 'jwt-decode';
import { authService } from '../services/authService.js';

const AuthContext = createContext(null);

const extractRole = (decoded) =>
  decoded?.role ||
  decoded?.['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] ||
  null;

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null);
  const [role, setRole] = useState(null);
  const [loading, setLoading] = useState(true);

  const applyToken = (token) => {
    if (!token) {
      localStorage.removeItem('pw_access_token');
      setUser(null);
      setRole(null);
      return null;
    }
    localStorage.setItem('pw_access_token', token);
    const decoded = jwtDecode(token);
    const resolvedRole = extractRole(decoded);
    setRole(resolvedRole);
    return resolvedRole;
  };

  useEffect(() => {
    const token = localStorage.getItem('pw_access_token');
    if (!token) {
      setLoading(false);
      return;
    }
    try {
      applyToken(token);
      authService
        .me()
        .then((res) => setUser(res.data))
        .catch(() => applyToken(null))
        .finally(() => setLoading(false));
    } catch {
      applyToken(null);
      setLoading(false);
    }
  }, []);

  const login = async (credentials) => {
    const res = await authService.login(credentials);
    const token = res.data?.accessToken || res.data?.token;
    if (res.data?.refreshToken) {
      localStorage.setItem('pw_refresh_token', res.data.refreshToken);
    }
    const resolvedRole = applyToken(token);
    setUser(res.data?.user || res.data);
    return resolvedRole;
  };

  const logout = async () => {
    const refreshToken = localStorage.getItem('pw_refresh_token');
    try {
      if (refreshToken) await authService.logout(refreshToken);
    } finally {
      localStorage.removeItem('pw_refresh_token');
      applyToken(null);
    }
  };

  return (
    <AuthContext.Provider value={{ user, setUser, role, loading, login, logout, applyToken }}>
      {children}
    </AuthContext.Provider>
  );
}

export const useAuth = () => useContext(AuthContext);