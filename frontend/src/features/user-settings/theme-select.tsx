"use client";

import { useQuery } from "@tanstack/react-query";
import { Palette } from "lucide-react";

import { preferencesResource } from "@/entities/user-settings";
import { resolveTheme, themeOptions, useThemeStore, type Theme } from "@/shared/model/appearance";
import { useCurrentUser } from "@/shared/model/auth";
import { SelectMenu } from "@/shared/ui/select-menu";

import { useSaveSettings } from "./use-save-settings";

export function useThemeSelection() {
  const { data: user, isPending: checkingSession } = useCurrentUser();
  const preferences = useQuery(preferencesResource.options(user?.id ?? ""));
  const guestTheme = useThemeStore((state) => state.theme);
  const setGuestTheme = useThemeStore((state) => state.setTheme);
  const save = useSaveSettings(preferencesResource, user?.id ?? "");

  function choose(theme: Theme) {
    if (user) save.mutate({ theme });
    else setGuestTheme(theme);
  }

  const loading = checkingSession || Boolean(user && preferences.isPending);

  return {
    loading,
    theme: resolveTheme(guestTheme, preferences.data?.theme, Boolean(user)),
    disabled: loading || save.isPending,
    isError: save.isError,
    choose,
  };
}

export function ThemeSelect({ compact, errorClassName }: { compact?: boolean; errorClassName?: string }) {
  const { theme, disabled, isError, choose } = useThemeSelection();

  return (
    <>
      <SelectMenu
        compact={compact}
        disabled={disabled}
        icon={<Palette aria-hidden="true" />}
        label="Тема оформления"
        onChange={choose}
        options={themeOptions}
        value={theme}
      />
      {isError && <p className={errorClassName} role="alert">Тема не сохранена</p>}
    </>
  );
}
