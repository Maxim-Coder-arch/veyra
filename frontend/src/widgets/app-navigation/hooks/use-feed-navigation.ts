import { usePathname } from "next/navigation";
import { useEffect, useMemo, useRef, useState, type KeyboardEvent } from "react";

import { useCurrentUser } from "@/shared/model/auth";

import { destinations, type NavigationDestination } from "../models/destinations.data";

function matchesRoute({ href }: NavigationDestination, pathname: string, hash: string) {
  const [path, fragment] = href.split("#");
  if (fragment) return path === pathname && hash === `#${fragment}`;
  return pathname === path || (path !== "/" && pathname.startsWith(`${path}/`));
}

export function useFeedNavigation() {
  const pathname = usePathname();
  const [hash, setHash] = useState("");
  const viewer = useCurrentUser();
  const audience = viewer.isPending ? undefined : viewer.data ? "member" : "guest";
  const [expanded, setExpanded] = useState(true);
  const [openBranches, setOpenBranches] = useState<ReadonlySet<string>>(() =>
    new Set(destinations.filter((item) => item.children?.length).map((item) => item.id)),
  );
  const toggleButtonRef = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    const updateHash = () => setHash(window.location.hash);
    updateHash();
    window.addEventListener("hashchange", updateHash);
    window.addEventListener("popstate", updateHash);
    return () => {
      window.removeEventListener("hashchange", updateHash);
      window.removeEventListener("popstate", updateHash);
    };
  }, [pathname]);

  const visible = useMemo(() => destinations.map((item) => ({
    ...item,
    children: item.children?.filter((child) => !child.audience || child.audience === audience),
  })), [audience]);

  const parent = visible.find((item) => item.children?.some((child) => matchesRoute(child, pathname, hash)));
  const activeBranch = parent?.id;
  const active = parent?.children?.find((child) => matchesRoute(child, pathname, hash))?.id ??
    visible.find((item) => matchesRoute(item, pathname, hash))?.id;

  useEffect(() => {
    if (!activeBranch) return;
    setOpenBranches((current) => current.has(activeBranch) ? current : new Set([...current, activeBranch]));
  }, [activeBranch, pathname, hash]);

  function toggleBranch(id: string) {
    setOpenBranches((current) => {
      const next = new Set(current);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });
  }

  function handleEscape(event: KeyboardEvent<HTMLElement>) {
    if (event.key !== "Escape" || event.defaultPrevented || !expanded) return;
    setExpanded(false);
    toggleButtonRef.current?.focus();
  }

  return {
    active,
    expanded,
    destinations: visible,
    openBranches,
    toggleButtonRef,
    toggleExpanded: () => setExpanded((current) => !current),
    toggleBranch,
    handleEscape,
  };
}
