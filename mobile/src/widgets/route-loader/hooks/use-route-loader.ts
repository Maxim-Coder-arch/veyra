import { usePathname, useSegments } from "expo-router";
import { useEffect, useRef, useState } from "react";

import { routeLoaderTiming } from "../models/loader.data";

export function useRouteLoader() {
  const pathname = usePathname();
  const segments = useSegments();
  const routeKey = `${pathname}|${segments.join("/")}`;
  const [visible, setVisible] = useState(false);
  const committed = useRef(routeKey);
  const showTimer = useRef<ReturnType<typeof setTimeout> | null>(null);
  const hideTimer = useRef<ReturnType<typeof setTimeout> | null>(null);

  useEffect(() => {
    if (routeKey === committed.current) return;

    committed.current = routeKey;

    if (showTimer.current) clearTimeout(showTimer.current);
    if (hideTimer.current) clearTimeout(hideTimer.current);

    setVisible(false);
    showTimer.current = setTimeout(() => {
      setVisible(true);
      hideTimer.current = setTimeout(
        () => setVisible(false),
        routeLoaderTiming.visibleMs,
      );
    }, routeLoaderTiming.showDelayMs);

    return () => {
      if (showTimer.current) clearTimeout(showTimer.current);
      if (hideTimer.current) clearTimeout(hideTimer.current);
    };
  }, [routeKey]);

  return visible;
}
