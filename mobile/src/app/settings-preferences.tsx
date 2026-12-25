import { useQuery } from "@tanstack/react-query";
import { useEffect } from "react";

import { preferencesResource } from "@/entities/user-settings";
import { normalizeTheme, useThemeStore } from "@/shared/model/appearance";
import { useCurrentUser } from "@/shared/model/auth";

let appearanceHydration: Promise<void> | undefined;

export function SettingsPreferences() {
  const { data: user } = useCurrentUser();
  const { data } = useQuery(preferencesResource.options(user?.id ?? ""));
  const theme = user ? normalizeTheme(data?.theme) : null;
  const reduceMotion = data?.reduceMotion ?? false;
  const setAccountTheme = useThemeStore((state) => state.setAccountTheme);
  const setReduceMotion = useThemeStore((state) => state.setReduceMotion);

  useEffect(() => {
    let current = true;
    appearanceHydration ??= Promise.resolve(useThemeStore.persist.rehydrate());
    void appearanceHydration.then(() => {
      if (!current) return;
      setAccountTheme(theme);
      setReduceMotion(reduceMotion);
    });

    return () => { current = false; };
  }, [setAccountTheme, setReduceMotion, theme, reduceMotion]);

  return null;
}
