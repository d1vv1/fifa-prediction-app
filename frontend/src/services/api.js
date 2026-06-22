import apiClient from './apiClient';

// Auth
export const devLogin = (email, displayName) =>
  apiClient.post('/api/auth/dev-login', { email, displayName });

// User
export const getMe = () =>
  apiClient.get('/api/me');

// Matches
export const getMatches = (params = {}) =>
  apiClient.get('/api/matches', { params });

export const getMatch = (id) =>
  apiClient.get(`/api/matches/${id}`);

// Match Votes
export const placeMatchVote = (matchId, predictedResult) =>
  apiClient.post(`/api/matches/${matchId}/vote`, { predictedResult });

// Categories
export const getCategories = () =>
  apiClient.get('/api/categories');

export const placeCategoryVote = (categoryId, predictedAnswer) =>
  apiClient.post(`/api/categories/${categoryId}/vote`, { predictedAnswer });

// Leaderboard
export const getLeaderboard = (params = {}) =>
  apiClient.get('/api/leaderboard', { params });

// Teams
export const getTeams = () =>
  apiClient.get('/api/teams');

// Admin
export const resolveCategory = (categoryId, correctAnswer) =>
  apiClient.post(`/api/admin/categories/${categoryId}/resolve`, { correctAnswer });

export const forceSync = () =>
  apiClient.post('/api/admin/sync');

