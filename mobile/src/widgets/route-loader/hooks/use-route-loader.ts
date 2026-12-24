import { usePathname } from "expo-router";
import { useCallback, useEffect, useRef, useState } from "react";

import { getRouteLabel } from "../helpers/get-route-label";
import { routeLoaderTiming } from "../models/loader.data";

type Timer = ReturnType<typeof setTimeout>;

export function useRouteLoader() {
  const pathname = usePathname();

  const [visible, setVisible] = useState(false);
  const [label, setLabel] = useState(() => getRouteLabel(pathname));

  const committedPathnameRef = useRef(pathname);
  const hideTimerRef = useRef<Timer | null>(null);

  const clearTimer = useCallback(() => {
    if (hideTimerRef.current) clearTimeout(hideTimerRef.current);
    hideTimerRef.current = null;
  }, []);

  useEffect(() => {
    if (pathname === committedPathnameRef.current) {
      return;
    }

    committedPathnameRef.current = pathname;
    clearTimer();

    setLabel(getRouteLabel(pathname));
    setVisible(true);

    hideTimerRef.current = setTimeout(() => {
      hideTimerRef.current = null;
      setVisible(false);
    }, routeLoaderTiming.minVisibleMs);
  }, [pathname, clearTimer]);

  useEffect(() => clearTimer, [clearTimer]);

  return {
    visible,
    label,
  };
}
