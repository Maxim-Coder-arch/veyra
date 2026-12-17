import { usePathname } from "next/navigation";

import { useCallback, useEffect, useRef, useState, type KeyboardEvent } from "react";

import { useThemeStore } from "@/shared/model/appearance";

import { destinations } from "../models/destinations.data";

export function useFeedNavigation() {
  const [expanded, setExpanded] = useState(true);

  const pathname = usePathname();

  const theme = useThemeStore((state) => state.theme);

  const setTheme = useThemeStore((state) => state.setTheme);

  const [active, setActive] = useState<string>(destinations[0].id);

  const toggleButtonRef = useRef<HTMLButtonElement>(null);

    useEffect(() => {
        const current = destinations.find(
            (destination) => pathname === destination.href || (destination.href !== "/" && pathname.startsWith(`${destination.href}/`)), );
        setActive(current?.id ?? "");
    }, [pathname]);

  const handleEscape = useCallback(
    (event: KeyboardEvent<HTMLElement>) => {

      if (event.key !== "Escape" || event.defaultPrevented || !expanded) { return; }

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
}