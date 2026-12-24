import Link from "next/link";

import type { ComponentProps } from "react";

export function NavigationLink({ href, ...props }: Omit<ComponentProps<typeof Link>, "onNavigate">) {
  return (
    <Link {...props} href={href} onNavigate={(event) => {
      if (typeof href !== "string") return;

      const target = new URL(href, window.location.href);
      const current = window.location;
      if (target.pathname !== current.pathname || target.search !== current.search || target.hash === current.hash) return;

      event.preventDefault();
      current.hash = target.hash;
      if (!target.hash) window.scrollTo(0, 0);
    }} />
  );
}
