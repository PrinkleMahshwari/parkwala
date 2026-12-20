import { ENV } from '../config/env.js';

let externalToastHandler = null;

export function registerPopupToastHandler(handler) {
  externalToastHandler = handler;
}

export function notifyPopup(message, type = 'info') {
  if (externalToastHandler) {
    externalToastHandler(message, type);
  }
}

export function getFriendlyError(error, fallback = 'Currently this feature is unavailable.') {
  if (!error) return fallback;

  const status = error.response?.status;
  const serverMsg =
    error.response?.data?.message ||
    error.response?.data?.error ||
    error.response?.data?.title;

  if (!error.response) {
    return 'Currently this feature is unavailable. Please check your connection and try again.';
  }
  if (status === 404) {
    return 'Currently this feature is unavailable.';
  }
  if (status === 400) {
    return serverMsg || 'Please check your input fields and try again.';
  }
  if (status === 401) {
    return serverMsg || 'Your session expired or credentials are invalid. Please sign in again.';
  }
  if (status === 403) {
    return serverMsg || 'You do not have permission to perform this action.';
  }
  if (status === 409) {
    return serverMsg || 'This record already exists or conflicts with an active booking.';
  }
  if (status === 429) {
    return 'Too many requests right now. Please wait a moment and try again.';
  }
  if (status >= 500) {
    return 'Currently this feature is unavailable.';
  }

  return !ENV.isProd && serverMsg ? serverMsg : fallback;
}