import axios, { AxiosError, type AxiosRequestConfig } from "axios";

declare module "axios" {
  export interface AxiosRequestConfig {
    skipAuthRefresh?: boolean;
    _retried?: boolean;
  }
}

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
}

let accessToken: string | null = null;
let refreshInFlight: Promise<string | null> | null = null;
let sessionExpiredHandler: (() => void) | null = null;

export const setAccessToken = (token: string | null) => {
  accessToken = token;
};

export const setSessionExpiredHandler = (handler: (() => void) | null) => {
  sessionExpiredHandler = handler;
};

export const api = axios.create({
  withCredentials: true,
  headers: { Accept: "application/json" },
});

api.interceptors.request.use((config) => {
  if (accessToken) {
    config.headers.set("Authorization", `Bearer ${accessToken}`);
  }

  return config;
});

const refreshAccessToken = async (): Promise<string | null> => {
  refreshInFlight ??= api
    .post<RefreshResponse>("/api/auth/refresh", undefined, { skipAuthRefresh: true })
    .then((response) => {
      accessToken = response.data.accessToken;
      return accessToken;
    })
    .catch(() => {
      accessToken = null;
      sessionExpiredHandler?.();
      return null;
    })
    .finally(() => {
      refreshInFlight = null;
    });

  return refreshInFlight;
};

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

const createApiError = (error: AxiosError): ApiError => {
  if (error.response) {
    return new ApiError(
      extractErrorMessage(error.response.data, error.response.status),
      error.response.status,
    );
  }

  return new ApiError("Не удалось выполнить запрос. Проверьте подключение и попробуйте снова.", 0);
};

const extractErrorMessage = (data: unknown, status: number): string => {
  if (typeof data === "string" && data.trim()) {
    return data;
  }

  if (data && typeof data === "object") {
    const record = data as Record<string, unknown>;

    if (record.errors && typeof record.errors === "object") {
      const firstError = Object.values(record.errors as Record<string, unknown>)
        .flatMap((value) => (Array.isArray(value) ? value : [value]))
        .find((value): value is string => typeof value === "string" && value.trim().length > 0);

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
};
