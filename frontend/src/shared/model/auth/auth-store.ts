"use client";

import { create } from "zustand";

import {
  authApi,
  type AuthResponse,
  type AuthUser,
  type LoginInput,
  type RegisterInput,
} from "@/shared/api/auth-api";
import { setAccessToken, setAuthHandlers } from "@/shared/api/http";

export type AuthStatus = "loading" | "authenticated" | "anonymous";

interface AuthState {
  user: AuthUser | null;
  status: AuthStatus;
  bootstrap: () => Promise<void>;
  login: (input: LoginInput) => Promise<void>;
  register: (input: RegisterInput) => Promise<void>;
  logout: () => Promise<void>;
  refreshUser: () => Promise<void>;
}

let bootstrapPromise: Promise<void> | null = null;

function applySession(session: AuthResponse) {
  setAccessToken(session.accessToken);
  useAuthStore.setState({ user: session.user, status: "authenticated" });
}

function clearSession() {
  setAccessToken(null);
  useAuthStore.setState({ user: null, status: "anonymous" });
}

export const useAuthStore = create<AuthState>()((set, get) => ({
  user: null,
  status: "loading",

  bootstrap: () => {
    bootstrapPromise ??= (async () => {
      try {
        const session = await authApi.refresh();
        applySession(session);

        try {
          const user = await authApi.me();
          set({ user });
        } catch {
          // The refresh response already contains the user; keep that snapshot.
        }
      } catch {
        clearSession();
      }
    })();

    return bootstrapPromise;
  },

  login: async (input) => {
    const session = await authApi.login(input);
    applySession(session);
  },

  register: async (input) => {
    const session = await authApi.register(input);
    applySession(session);
  },

  logout: async () => {
    try {
      await authApi.logout();
    } catch {
      // Local session is cleared even if the server token is already gone.
    }

    clearSession();
  },

  refreshUser: async () => {
    if (get().status !== "authenticated") return;

    const user = await authApi.me();
    set({ user });
  },
}));

setAuthHandlers({
  refresh: async () => {
    try {
      const session = await authApi.refresh();
      applySession(session);
      return true;
    } catch {
      clearSession();
      return false;
    }
  },
  onSessionExpired: clearSession,
});
