import { useLocation } from "react-router-dom";

import { useCallback, useEffect, useRef, useState, type KeyboardEvent } from "react";

import { useThemeStore } from "@/shared/model/appearance";

import { destinations } from "../models/destinations.data";

export const useFeedNavigation = () => {
  const [expanded, setExpanded] = useState(true);

  const { pathname, hash } = useLocation();

  const theme = useThemeStore((state) => state.theme);

  const setTheme = useThemeStore((state) => state.setTheme);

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
    destinations,
    toggleButtonRef,
    setTheme,
    toggleExpanded,
    handleNavigation,
    handleEscape,
  };
};
