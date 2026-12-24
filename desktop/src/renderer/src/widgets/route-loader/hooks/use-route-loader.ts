import { useCallback, useEffect, useRef, useState } from "react";
import { useLocation } from "react-router-dom";

import { getInternalNavigationTarget } from "../helpers/get-internal-navigation-target";
import { routeLoaderTiming } from "../models/loader.data";

type Timer = ReturnType<typeof setTimeout>;

export const useRouteLoader = () => {
  const location = useLocation();
  const routeKey = `${location.pathname}${location.search}${location.hash}`;
  const [visible, setVisible] = useState(false);

  const committedRouteKey = useRef(routeKey);
  const showTimer = useRef<Timer | null>(null);
  const failsafeTimer = useRef<Timer | null>(null);

  const clearTimers = useCallback(() => {
    if (showTimer.current !== null) clearTimeout(showTimer.current);
    if (failsafeTimer.current !== null) clearTimeout(failsafeTimer.current);
    showTimer.current = null;
    failsafeTimer.current = null;
  }, []);

  const finish = useCallback(() => {
    clearTimers();
    setVisible(false);
  }, [clearTimers]);

  const start = useCallback(() => {
    clearTimers();
    showTimer.current = setTimeout(
      () => setVisible(true),
      routeLoaderTiming.showDelayMs,
    );
    failsafeTimer.current = setTimeout(finish, routeLoaderTiming.failsafeMs);
  }, [clearTimers, finish]);

  useEffect(() => {
    const handleClick = (event: MouseEvent) => {
      const targetRoute = getInternalNavigationTarget(event);

      if (targetRoute && targetRoute !== committedRouteKey.current) {
        start();
      }
    };

    document.addEventListener("click", handleClick, true);
    window.addEventListener("pagehide", finish);

    return () => {
      document.removeEventListener("click", handleClick, true);
      window.removeEventListener("pagehide", finish);
      clearTimers();
    };
  }, [clearTimers, finish, start]);

  useEffect(() => {
    if (routeKey !== committedRouteKey.current) {
      committedRouteKey.current = routeKey;
      finish();
    }
  }, [routeKey, finish]);

  return visible;
};
