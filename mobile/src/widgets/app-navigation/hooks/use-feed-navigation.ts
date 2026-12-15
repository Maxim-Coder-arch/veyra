import { useLocalSearchParams, usePathname, useRouter } from "expo-router";
import { useCallback, useEffect, useState } from "react";

import { useThemeStore } from "@/shared/model/appearance";

import { destinations, type Destination } from "../models/destinations.data";

export function useFeedNavigation() {
  const pathname = usePathname();
  const router = useRouter();
  const params = useLocalSearchParams<{ section?: string }>();
  const theme = useThemeStore((state) => state.theme);
  const setTheme = useThemeStore((state) => state.setTheme);
  const [active, setActive] = useState<string>("home");

  useEffect(() => {
    if (pathname.startsWith("/authors")) {
      setActive("creators");
      return;
    }

    if (pathname.startsWith("/tranding")) {
      setActive("popular");
      return;
    }

    if (pathname === "/") {
      const matched = destinations.find(
        (item) => item.section && item.section === params.section,
      );

      setActive(matched?.id ?? "home");
      return;
    }

    setActive("");
  }, [params.section, pathname]);

  const handleNavigation = useCallback(
    (destination: Destination) => {
      if (destination.section) {
        router.push({
          pathname: "/",
          params: { section: destination.section },
        });
        return;
      }

      router.push(destination.href);
    },
    [router],
  );

  return {
    active,
    theme,
    destinations,
    setTheme,
    handleNavigation,
  };
}
