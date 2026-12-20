"use client";

import { create } from "zustand";
import { persist } from "zustand/middleware";
import { isFeedTheme, type FeedTheme } from "./themes";

interface ThemeState {
  theme: FeedTheme;
  setTheme: (theme: FeedTheme) => void;
}

export const useThemeStore = create<ThemeState>()(persist(
  (set) => ({ theme: "graphite", setTheme: (theme) => set({ theme }) }),
  {
    name: "veyra-theme",
    skipHydration: true,
    partialize: ({ theme }) => ({ theme }),
    storage: {
      getItem(name) {
        try {
          const theme = window.localStorage.getItem(name);
          return isFeedTheme(theme) ? { state: { theme }, version: 0 } : null;
        } catch {
          return null;
        }
      },
      setItem(name, { state }) {
        try { window.localStorage.setItem(name, state.theme); } catch { /* Storage is optional. */ }
      },
      removeItem(name) {
        try { window.localStorage.removeItem(name); } catch { /* Storage is optional. */ }
      },
    },
  },
));
