import AsyncStorage from "@react-native-async-storage/async-storage";
import axios, { AxiosError } from "axios";
import { Platform } from "react-native";

import type { AuthResponse } from "./auth-api";

declare module "axios" {
  export interface AxiosRequestConfig {
    skipAuthRefresh?: boolean;
    _retried?: boolean;
    _sessionGeneration?: number;
    _sentToken?: string | null;
  }
}

const ACCESS_TOKEN_KEY = "veyra.accessToken";
const ACCESS_TOKEN_EXPIRES_KEY = "veyra.accessTokenExpiresAt";
const SIGNED_OUT_KEY = "veyra.signedOut";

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

let accessToken: string | null = null;
let generation = 0;
let refreshInFlight: { generation: number; request: Promise<AuthResponse> } | undefined;
let sessionExpiredHandler: (() => void) | null = null;
let storage = Promise.resolve();

function persist(token: string | null, expiresAt?: string | null) {
  storage = storage.then(() => token
    ? AsyncStorage.multiSet([[ACCESS_TOKEN_KEY, token], [ACCESS_TOKEN_EXPIRES_KEY, expiresAt ?? ""], [SIGNED_OUT_KEY, ""]])
    : AsyncStorage.multiSet([[ACCESS_TOKEN_KEY, ""], [ACCESS_TOKEN_EXPIRES_KEY, ""], [SIGNED_OUT_KEY, "true"]]))
    .catch(() => undefined);
}

export const getSessionVersion = () => generation;

export function getAccessToken() {
  return accessToken;
}

export function setAccessToken(token: string | null, expiresAt?: string | null) {
  generation += 1;
  accessToken = token;
  persist(token, expiresAt);
}

export async function readStoredSession() {
  try {
    await storage;
    const entries = new Map(await AsyncStorage.multiGet([ACCESS_TOKEN_KEY, ACCESS_TOKEN_EXPIRES_KEY, SIGNED_OUT_KEY]));
    return {
      token: entries.get(ACCESS_TOKEN_KEY) || null,
      expiresAt: entries.get(ACCESS_TOKEN_EXPIRES_KEY) || null,
      signedOut: entries.get(SIGNED_OUT_KEY) === "true",
    };
  } catch {
    return { token: null, expiresAt: null, signedOut: false };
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
  config._sessionGeneration = generation;
  config._sentToken = accessToken;
  if (accessToken) config.headers.set("Authorization", `Bearer ${accessToken}`);
  else config.headers.delete("Authorization");
  return config;
}, undefined, { synchronous: true });

export function refreshSession(): Promise<AuthResponse> {
  const started = generation;
  if (refreshInFlight?.generation === started) return refreshInFlight.request;

  const request = api.post<AuthResponse>("/api/auth/refresh", undefined, { skipAuthRefresh: true })
    .then(({ data }) => {
      if (started !== generation) throw new axios.CanceledError("Session changed");
      accessToken = data.accessToken;
      persist(data.accessToken, data.expiresAt);
      return data;
    })
    .finally(() => {
      if (refreshInFlight?.request === request) refreshInFlight = undefined;
    });
  refreshInFlight = { generation: started, request };
  return request;
}

export async function endSession() {
  const pending = refreshInFlight?.request;
  setAccessToken(null);
  // Let any cookie rotation finish before revoking the server session.
  await pending?.catch(() => undefined);
  await api.post("/api/auth/logout", undefined, { skipAuthRefresh: true });
}

api.interceptors.response.use((response) => {
  if (response.config._sessionGeneration !== generation) throw new axios.CanceledError("Session changed");
  return response;
}, async (error: AxiosError) => {
  if (axios.isCancel(error)) throw error;
  const config = error.config;
  if (config?.signal?.aborted || (config && config._sessionGeneration !== generation)) {
    throw new axios.CanceledError("Request is no longer active");
  }
  if (error.response?.status !== 401 || !config || config.skipAuthRefresh || config._retried || !config._sentToken)
    throw createApiError(error);

  config._retried = true;
  try {
    if (accessToken === config._sentToken) await refreshSession();
  } catch (reason) {
    if (reason instanceof ApiError && (reason.status === 401 || reason.status === 403) &&
        config._sessionGeneration === generation) {
      setAccessToken(null);
      sessionExpiredHandler?.();
    }
    throw reason;
  }
  if (config.signal?.aborted || config._sessionGeneration !== generation)
    throw new axios.CanceledError("Request is no longer active");
  return api.request(config);
});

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
