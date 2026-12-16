export class ApiError extends Error {
  readonly status: number;

  constructor(message: string, status: number) {
    super(message);
    this.name = "ApiError";
    this.status = status;
  }
}

interface AuthHandlers {
  refresh: () => Promise<boolean>;
  onSessionExpired: () => void;
}

interface ApiRequestOptions extends Omit<RequestInit, "body"> {
  body?: unknown;
  skipAuthRefresh?: boolean;
}

let accessToken: string | null = null;
let authHandlers: AuthHandlers | null = null;
let refreshInFlight: Promise<boolean> | null = null;

export function setAccessToken(token: string | null) {
  accessToken = token;
}

export function setAuthHandlers(handlers: AuthHandlers) {
  authHandlers = handlers;
}

async function refreshSession(): Promise<boolean> {
  if (!authHandlers) return false;

  refreshInFlight ??= authHandlers.refresh().finally(() => {
    refreshInFlight = null;
  });

  return refreshInFlight;
}

export async function apiRequest<T>(path: string, options: ApiRequestOptions = {}): Promise<T> {
  const { body, skipAuthRefresh = false, headers, ...init } = options;

  const send = () =>
    fetch(path, {
      ...init,
      credentials: "include",
      headers: {
        Accept: "application/json",
        ...(body !== undefined ? { "Content-Type": "application/json" } : {}),
        ...(accessToken ? { Authorization: `Bearer ${accessToken}` } : {}),
        ...headers,
      },
      body: body !== undefined ? JSON.stringify(body) : undefined,
    });

  let response = await send();

  if (response.status === 401 && !skipAuthRefresh && authHandlers) {
    const refreshed = await refreshSession();

    if (refreshed) {
      response = await send();
    } else {
      authHandlers.onSessionExpired();
    }
  }

  return parseResponse<T>(response);
}

async function parseResponse<T>(response: Response): Promise<T> {
  const text = await response.text();
  let data: unknown = null;

  if (text) {
    try {
      data = JSON.parse(text);
    } catch {
      data = text;
    }
  }

  if (!response.ok) {
    throw new ApiError(extractErrorMessage(data, response.status), response.status);
  }

  return data as T;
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
}
