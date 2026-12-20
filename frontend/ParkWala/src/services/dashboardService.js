import apiClient from './apiClient.js';

const unwrap = (promise) => promise.then((res) => res.data?.items ?? res.data);

const softUnavailable = (promise, fallback) =>
  promise
    .then((res) => res.data?.items ?? res.data)
    .catch((err) => {
      if (err.response?.status === 404 || err.response?.status === 403) return fallback;
      throw err;
    });

/**
 * Simple per-key TTL cache + in-flight deduplication + 429 cooldown limiter.
 */
function createRateLimitedFetcher(key, fetcher, { ttlMs = 30_000, defaultCooldownMs = 15_000 } = {}) {
  let cachedValue = null;
  let cachedAt = 0;
  let inFlight = null;
  let blockedUntil = 0;

  return async (force = false) => {
    const now = Date.now();

    if (!force && cachedValue !== null && now - cachedAt < ttlMs) {
      return cachedValue;
    }

    if (!force && now < blockedUntil) {
      return cachedValue;
    }

    if (inFlight) {
      return inFlight;
    }

    inFlight = fetcher()
      .then((data) => {
        cachedValue = data;
        cachedAt = Date.now();
        blockedUntil = 0;
        return data;
      })
      .catch((err) => {
        const status = err?.response?.status;
        if (status === 404 || status === 403) {
          cachedValue = null;
          cachedAt = Date.now();
          return null;
        }
        if (status === 429) {
          const retryAfterHeader = err?.response?.headers?.['retry-after'];
          const retrySeconds = Number(retryAfterHeader);
          const cooldownMs =
            Number.isFinite(retrySeconds) && retrySeconds > 0
              ? Math.min(retrySeconds * 1000, 120_000)
              : defaultCooldownMs;
          blockedUntil = Date.now() + cooldownMs;
          return cachedValue;
        }
        throw err;
      })
      .finally(() => {
        inFlight = null;
      });

    return inFlight;
  };
}

const fetchAdminKpisLimited = createRateLimitedFetcher(
  'admin-kpis',
  () => apiClient.get('/api/admin/kpis', { skipGlobalToast: true }).then((res) => res.data?.items ?? res.data),
  { ttlMs: 30_000, defaultCooldownMs: 20_000 }
);

const fetchOwnerDashboardLimited = createRateLimitedFetcher(
  'owner-dashboard',
  () => apiClient.get('/api/owner/dashboard', { skipGlobalToast: true }).then((res) => res.data?.items ?? res.data),
  { ttlMs: 30_000, defaultCooldownMs: 20_000 }
);

const fetchCustomerDashboardLimited = createRateLimitedFetcher(
  'customer-dashboard',
  () => apiClient.get('/api/customer/dashboard', { skipGlobalToast: true }).then((res) => res.data?.items ?? res.data),
  { ttlMs: 30_000, defaultCooldownMs: 20_000 }
);

export const dashboardService = {
  // Admin
  getAdminKpis: (options = {}) => fetchAdminKpisLimited(Boolean(options?.force)),
  getAdminUsers: (params) => unwrap(apiClient.get('/api/admin/users', { params })),
  moderateUser: (id, payload) => unwrap(apiClient.patch(`/api/admin/users/${id}/moderate`, payload)),
  getVerifications: (params) => unwrap(apiClient.get('/api/admin/verifications', { params })),
  reviewVerification: (id, payload) =>
    unwrap(
      apiClient.patch(`/api/admin/verifications/${id}/review`, {
        approve: payload?.decision === 'Approve' || Boolean(payload?.approve),
        remarks: payload?.remarks ?? '',
      })
    ),
  getFeedbacks: (params) =>
    unwrap(apiClient.get('/api/admin/feedback', { params, skipGlobalToast: true })),
  featureFeedback: (id, payload) =>
    unwrap(apiClient.patch(`/api/admin/feedback/${id}/feature`, payload)),
  getActivityLogs: (params) => unwrap(apiClient.get('/api/admin/activity-logs', { params })),
  getQueries: (params) =>
    unwrap(apiClient.get('/api/admin/queries', { params, skipGlobalToast: true })),
  resolveQuery: (id, payload) =>
    unwrap(apiClient.patch(`/api/admin/queries/${id}/resolve`, payload)),
  sendTestEmail: (toEmail) =>
    unwrap(
      apiClient.post('/api/admin/test-email', null, {
        params: toEmail ? { toEmail } : undefined,
      })
    ),

  // Notifications (role-aware)
  getNotifications: (role) => {
    const url = role === 'Admin' ? '/api/admin/notifications' : '/api/notifications';
    return softUnavailable(apiClient.get(url, { skipGlobalToast: true }), []);
  },
  markNotificationRead: (id, role) => {
    const url =
      role === 'Admin'
        ? `/api/admin/notifications/${id}/read`
        : `/api/notifications/${id}/read`;
    return apiClient.patch(url, {}, { skipGlobalToast: true }).catch(() => null);
  },

  // Owner
  getOwnerDashboard: (options = {}) => fetchOwnerDashboardLimited(Boolean(options?.force)),
  getOwnerSpaces: () => unwrap(apiClient.get('/api/owner/spaces')),
  createOwnerSpace: (payload) => unwrap(apiClient.post('/api/owner/spaces', payload)),
  updateOwnerSpace: (id, payload) => unwrap(apiClient.put(`/api/owner/spaces/${id}`, payload)),
  uploadSpaceImage: (formData) =>
    unwrap(
      apiClient.post('/api/owner/spaces/upload', formData, {
        headers: { 'Content-Type': 'multipart/form-data' },
      })
    ),
  getOwnerBookings: () => unwrap(apiClient.get('/api/owner/bookings')),
  requestWithdrawal: (payload) => unwrap(apiClient.post('/api/owner/withdrawals', payload)),
  submitOwnerVerification: (payload) => unwrap(apiClient.post('/api/owner/verifications', payload)),
  getOwnerTransactions: (params) => unwrap(apiClient.get('/api/owner/transactions', { params })),
  rateCustomer: (payload) => unwrap(apiClient.post('/api/ratings/customer', payload)),

  // Shared Payments & Profile
  getPaymentMethods: () => unwrap(apiClient.get('/api/payment-methods')),
  addPaymentMethod: (payload) => unwrap(apiClient.post('/api/payment-methods', payload)),
  updateProfile: (payload) => unwrap(apiClient.put('/api/auth/profile', payload)),
  uploadProfilePhoto: (formData) =>
    unwrap(
      apiClient.post('/api/auth/profile/photo', formData, {
        headers: { 'Content-Type': 'multipart/form-data' },
      })
    ),

  // Customer
  getCustomerDashboard: (options = {}) => fetchCustomerDashboardLimited(Boolean(options?.force)),
  discoverSpaces: (params) =>
    unwrap(apiClient.get('/api/parkingspaces/discover', { params, skipGlobalToast: true })),
  getCustomerVehicles: () => unwrap(apiClient.get('/api/customer/vehicles')),
  addCustomerVehicle: (payload) => unwrap(apiClient.post('/api/customer/vehicles', payload)),
  deleteCustomerVehicle: (id) => unwrap(apiClient.delete(`/api/customer/vehicles/${id}`)),
  uploadLicenseDocument: (formData) =>
    unwrap(
      apiClient.post('/api/customer/license/upload', formData, {
        headers: { 'Content-Type': 'multipart/form-data' },
      })
    ),
  getCustomerBookings: (params) =>
    unwrap(apiClient.get('/api/bookings', { params, skipGlobalToast: true })),
  createBooking: (payload) => unwrap(apiClient.post('/api/bookings', payload)),
  cancelBooking: (id, payload) => unwrap(apiClient.patch(`/api/bookings/${id}/cancel`, payload)),
  payBooking: (bookingId, payload) => unwrap(apiClient.post(`/api/payments/pay/${bookingId}`, payload)),
  rateSpace: (payload) => unwrap(apiClient.post('/api/ratings/space', payload)),
  rateOwner: (payload) => unwrap(apiClient.post('/api/ratings/owner', payload)),
};