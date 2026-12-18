import { useEffect } from "react";

import { useThemeStore } from "@/shared/model/appearance";

export const useFeedShell = () => {
  const theme = useThemeStore((state) => state.theme);

  useEffect(() => {
    if (!useThemeStore.persist.hasHydrated()) {
      void useThemeStore.persist.rehydrate();
    }
  }, []);

  return {
    theme,
  };
};