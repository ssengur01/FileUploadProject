import axios from 'axios';

const API_BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5050';

const api = axios.create({
  baseURL: API_BASE_URL,
  headers: { 'Content-Type': 'application/json' },
});

// JWT token interceptor
api.interceptors.request.use((config) => {
  const token = localStorage.getItem('accessToken');
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

// 401 interceptor
api.interceptors.response.use(
  (res) => res,
  (err) => {
    if (err.response?.status === 401) {
      localStorage.removeItem('accessToken');
      window.location.href = '/login';
    }
    return Promise.reject(err);
  }
);

// ─── Auth ─────────────────────────────────────────────────────────────────────
export const authApi = {
  login: (email: string, password: string) =>
    api.post('/api/auth/login', { email, password }),
  register: (data: { email: string; password: string; firstName: string; lastName: string }) =>
    api.post('/api/auth/register', data),
};

// ─── Files ────────────────────────────────────────────────────────────────────
export const filesApi = {
  upload: (file: File) => {
    const formData = new FormData();
    formData.append('file', file);
    return api.post('/api/files/upload', formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
  },
  getMyFiles: () => api.get('/api/files'),
  download: (id: string) => api.get(`/api/files/${id}/download`, { responseType: 'blob' }),
  delete: (id: string) => api.delete(`/api/files/${id}`),
};

// ─── Metadata ────────────────────────────────────────────────────────────────
export const metadataApi = {
  getByFileId: (fileId: string) => api.get(`/api/metadata/${fileId}`),
  search: (q: string, take = 20) => api.get(`/api/metadata/search?q=${q}&take=${take}`),
  verify: (uniqueId: string) => api.get(`/api/metadata/verify/${uniqueId}`),
  summary: (uniqueId: string) => api.get(`/api/metadata/summary/${uniqueId}`),
  analytics: () => api.get('/api/metadata/analytics'),
  sync: () => api.post('/api/metadata/sync'),
  syncGhostData: (validUniqueIds: string[]) => api.post('/api/metadata/sync-ghost-data', { validUniqueIds }),
};

// ─── Users ───────────────────────────────────────────────────────────────────
export const usersApi = {
  getMe: () => api.get('/api/users/me'),
  getAll: () => api.get('/api/users'),
};

export default api;
