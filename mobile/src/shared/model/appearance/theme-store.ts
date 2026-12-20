import AsyncStorage from "@react-native-async-storage/async-storage";

import { create } from "zustand";

import { createJSONStorage, persist } from "zustand/middleware";

import { feedPalettes } from "./palette";

import type { FeedTheme } from "./themes";

interface ThemeState {
  theme: FeedTheme;
  reduceMotion: boolean;
  setTheme: (theme: FeedTheme) => void;
  setReduceMotion: (reduceMotion: boolean) => void;
}

export const useThemeStore = create<ThemeState>()(
  persist(
    (set) => ({
      theme: "graphite",
      reduceMotion: false,
      setTheme: (theme) => set({ theme }),
      setReduceMotion: (reduceMotion) => set({ reduceMotion }),
    }),
    {
      name: "veyra-theme",
      storage: createJSONStorage(() => AsyncStorage),
      partialize: ({ theme }) => ({ theme }),
    },
  ),
);

export function useFeedPalette() {
  const theme = useThemeStore((state) => state.theme);

  return feedPalettes[theme];
}
