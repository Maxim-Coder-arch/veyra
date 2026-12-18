export const getInternalNavigationTarget = (event: MouseEvent): string | null => {
  const hasModifier =
    event.metaKey || event.ctrlKey || event.shiftKey || event.altKey;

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

  const href = anchor.getAttribute("href");

  if (!href || !href.startsWith("#/")) {
    return null;
  }

  return href.slice(1);
};
