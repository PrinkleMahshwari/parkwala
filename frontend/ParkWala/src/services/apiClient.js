import axios from 'axios';
import { ENV } from '../config/env.js';
import { getFriendlyError, notifyPopup } from '../utils/errorMessages.js';

const apiClient = axios.create({
  baseURL: ENV.apiBaseUrl,
  withCredentials: true,
  headers: { 'Content-Type': 'application/json' },
});

apiClient.interceptors.request.use((config) => {
  const token = localStorage.getItem('pw_access_token');
  if (token) config.headers.Authorization = `Bearer ${token}`;
  if (config.data instanceof FormData) {
    delete config.headers['Content-Type'];
  }
  return config;
});

apiClient.interceptors.response.use(
  (res) => res,
  (err) => {
    if (err.response?.status === 401) {
      localStorage.removeItem('pw_access_token');
    }
    if (!err.config?.skipGlobalToast) {
      notifyPopup(getFriendlyError(err), 'error');
    }
    return Promise.reject(err);
  }
);

export default apiClient;