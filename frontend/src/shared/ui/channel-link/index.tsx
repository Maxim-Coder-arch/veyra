import Link from "next/link";
import type { ReactNode } from "react";

import { channelPath, isChannelId } from "@/shared/config/navigation";

export function ChannelLink({ channelId, children, className, label, onClick, menuItem }: {
  channelId?: string | null;
  children: ReactNode;
  className?: string;
  label?: string;
  onClick?: () => void;
  menuItem?: boolean;
}) {
  if (!isChannelId(channelId)) return <span className={className}>{children}</span>;

  return (
    <Link aria-label={label} className={className} href={channelPath(channelId)} onClick={onClick}
      prefetch={false} role={menuItem ? "menuitem" : undefined}>
      {children}
    </Link>
  );
}
