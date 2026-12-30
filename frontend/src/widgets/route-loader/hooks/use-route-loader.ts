import { usePathname, useSearchParams } from "next/navigation";

import { useCallback, useEffect, useRef, useState } from "react";

import {
  createLocationRouteKey,
  createRouteKey,
} from "../helpers/create-route-key";
import { getInternalNavigationTarget } from "../helpers/get-internal-navigation-target";
import { routeLoaderTiming } from "../models/loader.data";

type Timer = ReturnType<typeof setTimeout>;

export function useRouteLoader() {
  const routeKey = createRouteKey(usePathname(), useSearchParams());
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
    showTimer.current = setTimeout(() => setVisible(true), routeLoaderTiming.showDelayMs);
    failsafeTimer.current = setTimeout(finish, routeLoaderTiming.failsafeMs);
  }, [clearTimers, finish]);

  useEffect(() => {
    const handleClick = (event: MouseEvent) => {
      if (getInternalNavigationTarget(event)) start();
    };

    const handlePopState = () => {
      if (createLocationRouteKey() === committedRouteKey.current) {
        finish();
      } else {
        start();
      }
    };

    const handleSearch = (event: SubmitEvent) => {
      if (event.defaultPrevented || !(event.target instanceof HTMLFormElement)) return;
      if (!event.target.hasAttribute("data-route-search")) return;

      const target = new URL(event.target.action);
      target.search = "";
      new FormData(event.target).forEach((value, name) => {
        if (typeof value === "string") target.searchParams.append(name, value);
      });

      if (createLocationRouteKey(target) !== committedRouteKey.current) start();
    };

    document.addEventListener("click", handleClick, true);
    document.addEventListener("submit", handleSearch, true);
    window.addEventListener("popstate", handlePopState);
    window.addEventListener("pagehide", finish);

    return () => {
      document.removeEventListener("click", handleClick, true);
      document.removeEventListener("submit", handleSearch, true);
      window.removeEventListener("popstate", handlePopState);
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
}
