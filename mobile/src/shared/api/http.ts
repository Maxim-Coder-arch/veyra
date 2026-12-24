import AsyncStorage from "@react-native-async-storage/async-storage";
import axios, { AxiosError, type AxiosRequestConfig } from "axios";
import { Platform } from "react-native";

declare module "axios" {
  export interface AxiosRequestConfig {
    skipAuthRefresh?: boolean;
    _retried?: boolean;
  }
}

const ACCESS_TOKEN_KEY = "veyra.accessToken";
const ACCESS_TOKEN_EXPIRES_KEY = "veyra.accessTokenExpiresAt";

const defaultApiUrl =
  Platform.OS === "android" ? "http://10.0.2.2:5189" : "http://localhost:5189";

export const apiBaseUrl = (
  process.env.EXPO_PUBLIC_API_URL ?? defaultApiUrl
).replace(/\/+$/, "");

export class ApiError extends Error {
  readonly status: number;

  constructor(message: string, status: number) {
    super(message);
    this.name = "ApiError";
    this.status = status;
  }
}

interface RefreshResponse {
  accessToken: string;
  expiresAt?: string;
}

let accessToken: string | null = null;
let refreshInFlight: Promise<string | null> | null = null;
let sessionExpiredHandler: (() => void) | null = null;

function persistAccessToken(token: string | null, expiresAt?: string | null) {
  if (token) {
    void AsyncStorage.multiSet([
      [ACCESS_TOKEN_KEY, token],
      [ACCESS_TOKEN_EXPIRES_KEY, expiresAt ?? ""],
    ]);
    return;
  }

  void AsyncStorage.multiRemove([ACCESS_TOKEN_KEY, ACCESS_TOKEN_EXPIRES_KEY]);
}

export function getAccessToken() {
  return accessToken;
}

export function setAccessToken(token: string | null, expiresAt?: string | null) {
  accessToken = token;
  persistAccessToken(token, expiresAt);
}

export async function loadStoredAccessToken(): Promise<{
  token: string;
  expiresAt: string | null;
} | null> {
  try {
    const entries = await AsyncStorage.multiGet([
      ACCESS_TOKEN_KEY,
      ACCESS_TOKEN_EXPIRES_KEY,
    ]);
    const token = entries[0]?.[1];

    if (!token) return null;

    return { token, expiresAt: entries[1]?.[1] || null };
  } catch {
    return null;
  }
}

export function setSessionExpiredHandler(handler: (() => void) | null) {
  sessionExpiredHandler = handler;
}

export const api = axios.create({
  baseURL: apiBaseUrl,
  withCredentials: true,
  timeout: 20000,
  headers: { Accept: "application/json" },
});

api.interceptors.request.use((config) => {
  if (accessToken) {
    config.headers.set("Authorization", `Bearer ${accessToken}`);
  }

  return config;
});

async function refreshAccessToken(): Promise<string | null> {
  refreshInFlight ??= api
    .post<RefreshResponse>("/api/auth/refresh", undefined, {
      skipAuthRefresh: true,
    })
    .then((response) => {
      accessToken = response.data.accessToken;
      persistAccessToken(accessToken, response.data.expiresAt);
      return accessToken;
    })
    .catch(() => {
      accessToken = null;
      persistAccessToken(null);
      sessionExpiredHandler?.();
      return null;
    })
    .finally(() => {
      refreshInFlight = null;
    });

  return refreshInFlight;
}

api.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const config: AxiosRequestConfig | undefined = error.config;

    if (
      error.response?.status === 401 &&
      config &&
      !config.skipAuthRefresh &&
      !config._retried
    ) {
      config._retried = true;
      const token = await refreshAccessToken();

      if (token) {
        return api.request(config);
      }
    }

    return Promise.reject(createApiError(error));
  },
);

function createApiError(error: AxiosError): ApiError {
  if (error.response) {
    return new ApiError(
      extractErrorMessage(error.response.data, error.response.status),
      error.response.status,
    );
  }

  return new ApiError(
    "Не удалось выполнить запрос. Проверьте подключение и попробуйте снова.",
    0,
  );
}

function extractErrorMessage(data: unknown, status: number): string {
  if (typeof data === "string" && data.trim()) {
    return data;
  }

  if (data && typeof data === "object") {
    const record = data as Record<string, unknown>;

    if (record.errors && typeof record.errors === "object") {
      const firstError = Object.values(record.errors as Record<string, unknown>)
        .flatMap((value) => (Array.isArray(value) ? value : [value]))
        .find(
          (value): value is string =>
            typeof value === "string" && value.trim().length > 0,
        );

      if (firstError) return firstError;
    }

    for (const key of ["message", "detail", "title"]) {
      const value = record[key];

      if (typeof value === "string" && value.trim()) {
        return value;
      }
    }
  }

  switch (status) {
    case 400:
      return "Проверьте введённые данные.";
    case 401:
      return "Требуется вход в аккаунт.";
    case 403:
      return "Недостаточно прав.";
    case 404:
      return "Данные не найдены.";
    default:
      return "Не удалось выполнить запрос. Попробуйте позже.";
  }
}
