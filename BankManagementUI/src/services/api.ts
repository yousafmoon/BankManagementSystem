import axios from "axios";
import {
  AUTH_UNAUTHORIZED_EVENT,
  readAuthSession,
} from "./authStorage";

const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL,
  headers: {
    "Content-Type": "application/json",
  },
  timeout: 15000,
});

function isLoginRequest(url: string | undefined): boolean {
  return url?.replace(/\/+$/, "").endsWith("/auth/login") ?? false;
}

api.interceptors.request.use((config) => {
  if (!isLoginRequest(config.url)) {
    const session = readAuthSession();

    if (session) {
      config.headers.Authorization = `Bearer ${session.token}`;
    }
  }

  return config;
});

api.interceptors.response.use(
  (response) => response,
  (error: unknown) => {
    if (
      axios.isAxiosError(error) &&
      error.response?.status === 401 &&
      !isLoginRequest(error.config?.url)
    ) {
      window.dispatchEvent(new Event(AUTH_UNAUTHORIZED_EVENT));
    }

    return Promise.reject(error);
  },
);

export default api;
