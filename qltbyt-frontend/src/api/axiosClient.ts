import axios from 'axios';
import { useAuthStore } from '@/store/authStore';
import { getApiOrigin } from '@/utils/apiBase';
import type { ApiResponse, UserInfo } from '@/types/api';

const axiosClient = axios.create({
  // Production: VITE_API_BASE_URL=http://27.118.16.152:8016
  // Development: để trống để Vite proxy /api, /files, ...
  baseURL: getApiOrigin(),
  headers: { 'Content-Type': 'application/json' },
});

axiosClient.interceptors.request.use((config) => {
  const token = useAuthStore.getState().token;
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

let refresh: { token: string; request: Promise<void> } | undefined;

export function refreshSessionPermissions(): Promise<void> {
  const { token } = useAuthStore.getState();
  if (!token) return Promise.resolve();
  if (refresh?.token === token) return refresh.request;

  const request = axiosClient.get<ApiResponse<UserInfo>>('/api/auth/me').then(({ data }) => {
    if (data.data && useAuthStore.getState().token === token) {
      useAuthStore.getState().setAuth(token, data.data);
    }
  }).finally(() => {
    if (refresh?.request === request) refresh = undefined;
  });
  refresh = { token, request };
  return request;
}

axiosClient.interceptors.response.use(
  (res) => res,
  (error) => {
    if (error.response?.status === 401) {
      const activeToken = useAuthStore.getState().token;
      if (!activeToken || error.config?.headers?.Authorization === `Bearer ${activeToken}`) {
        useAuthStore.getState().logout();
        if (window.location.pathname !== '/login') {
          window.location.href = '/login';
        }
      }
    }
    if (error.response?.status === 403 && error.config?.url !== '/api/auth/me') {
      void refreshSessionPermissions().catch(() => undefined);
    }
    return Promise.reject(error);
  },
);

export default axiosClient;
