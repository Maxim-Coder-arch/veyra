import AsyncStorage from "@react-native-async-storage/async-storage";

import { create } from "zustand";

import { createJSONStorage, persist } from "zustand/middleware";

import { feedPalettes } from "./palette";

import { defaultTheme, readStoredTheme, type FeedTheme } from "./themes";

interface ThemeState {
  theme: FeedTheme;
  accountTheme: FeedTheme | null;
  reduceMotion: boolean;
  setTheme: (theme: FeedTheme) => void;
  setAccountTheme: (theme: FeedTheme | null) => void;
  setReduceMotion: (reduceMotion: boolean) => void;
}

export const useThemeStore = create<ThemeState>()(
  persist(
    (set) => ({
      theme: defaultTheme,
      accountTheme: null,
      reduceMotion: false,
      setTheme: (theme) => set({ theme }),
      setAccountTheme: (accountTheme) => set({ accountTheme }),
      setReduceMotion: (reduceMotion) => set({ reduceMotion }),
    }),
    {
      name: "veyra-theme",
      storage: createJSONStorage(() => AsyncStorage),
      version: 1,
      skipHydration: true,
      migrate: (state) => ({ theme: readStoredTheme(state) }),
      merge: (state, current) => ({ ...current, theme: readStoredTheme(state) }),
      partialize: ({ theme }) => ({ theme }),
    },
  ),
);

export function useFeedPalette() {
  const theme = useThemeStore((state) => state.accountTheme ?? state.theme);

  return feedPalettes[theme];
}
