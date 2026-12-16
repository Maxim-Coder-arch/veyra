import { apiRequest } from "./http";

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
  register: (input: RegisterInput) =>
    apiRequest<AuthResponse>("/api/auth/register", {
      method: "POST",
      body: input,
      skipAuthRefresh: true,
    }),

  login: (input: LoginInput) =>
    apiRequest<AuthResponse>("/api/auth/login", {
      method: "POST",
      body: input,
      skipAuthRefresh: true,
    }),

  refresh: () =>
    apiRequest<AuthResponse>("/api/auth/refresh", {
      method: "POST",
      skipAuthRefresh: true,
    }),

  me: () => apiRequest<AuthUser>("/api/auth/me"),

  logout: () =>
    apiRequest<{ message?: string } | null>("/api/auth/logout", {
      method: "POST",
      skipAuthRefresh: true,
    }),
};
