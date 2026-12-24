import { api, endSession, refreshSession } from "./http";

export interface AuthUser {
  id: string;
  username: string;
  displayName: string;
  email: string;
  avatarUrl: string | null;
  description: string | null;
  createdAt: string;
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  user: AuthUser;
}

export interface LoginInput {
  email: string;
  password: string;
}

export interface RegisterInput {
  userName: string;
  email: string;
  password: string;
  displayName?: string;
}

export const authApi = {
  register: async (input: RegisterInput) =>
    (
      await api.post<AuthResponse>("/api/auth/register", input, {
        skipAuthRefresh: true,
      })
    ).data,

  login: async (input: LoginInput) =>
    (
      await api.post<AuthResponse>("/api/auth/login", input, {
        skipAuthRefresh: true,
      })
    ).data,

  refresh: refreshSession,

  me: async (signal?: AbortSignal) => (await api.get<AuthUser>("/api/auth/me", { signal })).data,

  logout: endSession,
};
