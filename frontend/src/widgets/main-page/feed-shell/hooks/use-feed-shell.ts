import { useEffect, useState } from "react";

import { useThemeStore } from "@/shared/model/appearance";

export function useFeedShell() {
  const theme = useThemeStore((state) => state.theme);
  const [expanded, setExpanded] = useState(true);

  useEffect(() => {
    if (!useThemeStore.persist.hasHydrated()) {
      void useThemeStore.persist.rehydrate();
    }
  }, []);

  return {
    theme,
    expanded,
    setExpanded,
  };
}