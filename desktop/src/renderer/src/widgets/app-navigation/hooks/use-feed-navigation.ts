import { useQuery } from "@tanstack/react-query";
import { useLocation } from "react-router-dom";

import { useCallback, useEffect, useRef, useState, type KeyboardEvent } from "react";

import { preferencesResource } from "@/entities/user-settings";
import { useSaveSettings } from "@/features/user-settings/use-save-settings";
import { resolveTheme, useThemeStore, type FeedTheme } from "@/shared/model/appearance";
import { useCurrentUser } from "@/shared/model/auth";

import { destinations } from "../models/destinations.data";

export const useFeedNavigation = () => {
  const [expanded, setExpanded] = useState(true);

  const { pathname, hash } = useLocation();

  const { data: user, isPending: checkingSession } = useCurrentUser();
  const preferences = useQuery(preferencesResource.options(user?.id ?? ""));
  const guestTheme = useThemeStore((state) => state.theme);
  const setGuestTheme = useThemeStore((state) => state.setTheme);
  const theme = resolveTheme(guestTheme, preferences.data?.theme, Boolean(user));
  const save = useSaveSettings(preferencesResource, user?.id ?? "");

  function setTheme(value: FeedTheme) {
    if (user) save.mutate({ theme: value });
    else setGuestTheme(value);
  }

  const [active, setActive] = useState<string>(destinations[0].id);

  const toggleButtonRef = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    const syncActive = () => {
      if (pathname.startsWith("/authors")) {
        setActive("creators");
        return;
      }

      if (pathname.startsWith("/tranding")) {
        setActive("popular");
        return;
      }

      if (pathname !== "/") {
        setActive("");
        return;
      }

      const id = hash.replace(/^#/, "");
      setActive(destinations.find((item) => item.id === id)?.id ?? "home");
    };

    syncActive();
  }, [hash, pathname]);

  const handleEscape = useCallback(
    (event: KeyboardEvent<HTMLElement>) => {
      if (event.key !== "Escape" || event.defaultPrevented || !expanded) {
        return;
      }

      setExpanded(false);

      toggleButtonRef.current?.focus();
    },
    [expanded],
  );

  const toggleExpanded = useCallback(() => {
    setExpanded((current) => !current);
  }, []);

  const handleNavigation = useCallback((id: string) => {
    setActive(id);
  }, []);

  return {
    active,
    expanded,
    theme,
    themePending: checkingSession || Boolean(user && preferences.isPending) || save.isPending,
    themeError: save.isError,
    destinations,
    toggleButtonRef,
    setTheme,
    toggleExpanded,
    handleNavigation,
    handleEscape,
  };
};
