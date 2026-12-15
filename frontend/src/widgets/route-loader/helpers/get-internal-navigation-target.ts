import { createLocationRouteKey } from "./create-route-key";

export function getInternalNavigationTarget(event: MouseEvent): URL | null {
  const hasModifier = event.metaKey || event.ctrlKey || event.shiftKey || event.altKey;

  if (event.defaultPrevented || event.button !== 0 || hasModifier) {
    return null;
  }

  const anchor = (event.target as Element | null)?.closest<HTMLAnchorElement>(
    "a[href]",
  );

  if (!anchor || anchor.hasAttribute("download")) {
    return null;
  }

  if (anchor.target && anchor.target !== "_self") {
    return null;
  }

  const url = new URL(anchor.href, window.location.href);

  if (url.origin !== window.location.origin) {
    return null;
  }

  const isSameRoute = createLocationRouteKey(url) === createLocationRouteKey(window.location);

  return isSameRoute ? null : url;
}