"use client";

import { useQuery } from "@tanstack/react-query";
import { Palette } from "lucide-react";

import { preferencesResource } from "@/entities/user-settings";
import { resolveTheme, themeOptions, useThemeStore, type Theme } from "@/shared/model/appearance";
import { useCurrentUser } from "@/shared/model/auth";
import { SelectMenu } from "@/shared/ui/select-menu";

import { useSaveSettings } from "./use-save-settings";

export function ThemeSelect({ compact, errorClassName }: { compact?: boolean; errorClassName?: string }) {
  const { data: user, isPending: checkingSession } = useCurrentUser();
  const preferences = useQuery(preferencesResource.options(user?.id ?? ""));
  const guestTheme = useThemeStore((state) => state.theme);
  const setGuestTheme = useThemeStore((state) => state.setTheme);
  const save = useSaveSettings(preferencesResource, user?.id ?? "");

  function choose(theme: Theme) {
    if (user) save.mutate({ theme });
    else setGuestTheme(theme);
  }

  return (
    <>
      <SelectMenu
        compact={compact}
        disabled={checkingSession || Boolean(user && preferences.isPending) || save.isPending}
        icon={<Palette aria-hidden="true" />}
        label="Тема оформления"
        onChange={choose}
        options={themeOptions}
        value={resolveTheme(guestTheme, preferences.data?.theme, Boolean(user))}
      />
      {save.isError && <p className={errorClassName} role="alert">Тема не сохранена</p>}
    </>
  );
}
