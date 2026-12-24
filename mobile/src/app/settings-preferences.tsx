import { useQuery } from "@tanstack/react-query";
import { useEffect } from "react";

import { preferencesResource } from "@/entities/user-settings";
import { useThemeStore } from "@/shared/model/appearance";
import { useCurrentUser } from "@/shared/model/auth";

export function SettingsPreferences() {
  const { data: user } = useCurrentUser();
  const { data } = useQuery(preferencesResource.options(user?.id ?? ""));
  const theme = data?.theme;
  const reduceMotion = data?.reduceMotion ?? false;
  const setTheme = useThemeStore((state) => state.setTheme);
  const setReduceMotion = useThemeStore((state) => state.setReduceMotion);

  useEffect(() => {
    if (theme) setTheme(theme);
  }, [setTheme, theme]);

  useEffect(() => {
    setReduceMotion(reduceMotion);
  }, [reduceMotion, setReduceMotion]);

  return null;
}
