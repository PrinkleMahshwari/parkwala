import apiClient from './apiClient.js';

export const publicService = {
  getHealth: () => apiClient.get('/api/health', { skipGlobalToast: true }),
  getTestimonials: () => apiClient.get('/api/feedbacks/testimonials', { skipGlobalToast: true }),
  submitFeedback: (payload) => apiClient.post('/api/public/feedback', payload),
  submitQuery: (payload) => apiClient.post('/api/public/queries', payload),
};