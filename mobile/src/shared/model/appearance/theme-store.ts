import AsyncStorage from "@react-native-async-storage/async-storage";
import { create } from "zustand";
import { createJSONStorage, persist } from "zustand/middleware";

import { feedPalettes } from "./palette";
import type { FeedTheme } from "./themes";

interface ThemeState {
  theme: FeedTheme;
  setTheme: (theme: FeedTheme) => void;
}

export const useThemeStore = create<ThemeState>()(
  persist(
    (set) => ({
      theme: "aurora",
      setTheme: (theme) => set({ theme }),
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
