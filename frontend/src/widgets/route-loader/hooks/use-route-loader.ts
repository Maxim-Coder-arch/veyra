import { usePathname, useSearchParams } from "next/navigation";

import { useCallback, useEffect, useRef, useState } from "react";

import {
  createLocationRouteKey,
  createRouteKey,
} from "../helpers/create-route-key";
import { getInternalNavigationTarget } from "../helpers/get-internal-navigation-target";
import { getRouteLabel } from "../helpers/get-route-label";
import { routeLoaderTiming } from "../models/loader.data";

type Timer = ReturnType<typeof setTimeout>;

export function useRouteLoader() {
  const pathname = usePathname();
  const searchParams = useSearchParams();

  const routeKey = createRouteKey(pathname, searchParams);

  const [visible, setVisible] = useState(false);
  const [label, setLabel] = useState(() => getRouteLabel(pathname));

  const committedRouteKeyRef = useRef(routeKey);
  const activeRef = useRef(false);
  const startedAtRef = useRef(0);
  const hideTimerRef = useRef<Timer | null>(null);
  const failsafeTimerRef = useRef<Timer | null>(null);

  const clearTimers = useCallback(() => {
    if (hideTimerRef.current) clearTimeout(hideTimerRef.current);
    if (failsafeTimerRef.current) clearTimeout(failsafeTimerRef.current);

    hideTimerRef.current = null;
    failsafeTimerRef.current = null;
  }, []);

  const hide = useCallback(() => {
    clearTimers();
    activeRef.current = false;
    setVisible(false);
  }, [clearTimers]);

  const show = useCallback(
    (targetPathname: string) => {
      clearTimers();

      activeRef.current = true;
      startedAtRef.current = performance.now();

      setLabel(getRouteLabel(targetPathname));
      setVisible(true);

      failsafeTimerRef.current = setTimeout(hide, routeLoaderTiming.failsafeMs);
    },
    [clearTimers, hide],
  );

  useEffect(() => {
    const handleClick = (event: MouseEvent) => {
      const target = getInternalNavigationTarget(event);

      if (target) show(target.pathname);
    };

    const handlePopState = () => {
      if (createLocationRouteKey() !== committedRouteKeyRef.current) {
        show(window.location.pathname);
      }
    };

    document.addEventListener("click", handleClick, true);
    window.addEventListener("popstate", handlePopState);

    return () => {
      document.removeEventListener("click", handleClick, true);
      window.removeEventListener("popstate", handlePopState);
    };
  }, [show]);

  useEffect(() => {
    if (routeKey === committedRouteKeyRef.current) {
      return;
    }

    committedRouteKeyRef.current = routeKey;

    if (!activeRef.current) {
      show(pathname);
    }

    clearTimers();

    const elapsed = performance.now() - startedAtRef.current;
    const remaining = Math.max(0, routeLoaderTiming.minVisibleMs - elapsed);

    hideTimerRef.current = setTimeout(hide, remaining);
  }, [routeKey, pathname, show, hide, clearTimers]);

  useEffect(() => clearTimers, [clearTimers]);

  return {
    visible,
    label,
  };
}