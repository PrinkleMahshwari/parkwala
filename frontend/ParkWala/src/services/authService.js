import apiClient from './apiClient.js';
import { ENV } from '../config/env.js';

const ROLE_TO_ENUM = {
  Owner: 2,
  Customer: 3,
};

function normalizeRegisterPayload(payload) {
  const rawRole = payload?.role;
  const role =
    typeof rawRole === 'number'
      ? rawRole
      : ROLE_TO_ENUM[String(rawRole ?? '').trim()] ?? 3;

  const { confirmPassword: _ignored, ...rest } = payload ?? {};

  return {
    ...rest,
    fullName: (rest.fullName ?? '').trim(),
    email: (rest.email ?? '').trim().toLowerCase(),
    phoneNumber: (rest.phoneNumber ?? '').trim(),
    role,
  };
}

export const authService = {
  login: (payload) => apiClient.post('/api/auth/login', payload, { skipGlobalToast: true }),
  register: (payload) =>
    apiClient.post('/api/auth/register', normalizeRegisterPayload(payload), { skipGlobalToast: true }),
  refresh: (refreshToken) => apiClient.post('/api/auth/refresh', { refreshToken }),
  logout: (refreshToken) => apiClient.post('/api/auth/logout', { refreshToken }),
  me: () => apiClient.get('/api/auth/me', { skipGlobalToast: true }),
  getGoogleLoginUrl: () => `${ENV.apiBaseUrl}/api/auth/google-login`,
};