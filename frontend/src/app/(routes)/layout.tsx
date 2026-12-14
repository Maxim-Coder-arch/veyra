import type { PropsWithChildren } from "react";
import { FeedShell } from "@/widgets/feed-shell";

export default function FeedLayout({ children }: PropsWithChildren) {
  return <FeedShell>{children}</FeedShell>;
}
