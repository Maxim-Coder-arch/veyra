import { create } from "zustand";
import { persist } from "zustand/middleware";
import { defaultTheme, normalizeTheme, type FeedTheme } from "./themes";

interface ThemeState {
  theme: FeedTheme;
  setTheme: (theme: FeedTheme) => void;
}

export const useThemeStore = create<ThemeState>()(persist(
  (set) => ({ theme: defaultTheme, setTheme: (theme) => set({ theme }) }),
  {
    name: "veyra-theme",
    skipHydration: true,
    partialize: ({ theme }) => ({ theme }),
    storage: {
      getItem(name) {
        try {
          const saved = window.localStorage.getItem(name);
          if (saved === null) return null;
          const theme = normalizeTheme(saved);
          if (theme !== saved) window.localStorage.setItem(name, theme);
          return { state: { theme }, version: 0 };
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
