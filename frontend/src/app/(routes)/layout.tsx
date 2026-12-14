import type { PropsWithChildren } from "react";
import { FeedShell } from "@/widgets/main-page/feed-shell";

export default function FeedLayout({ children }: PropsWithChildren) {
  return <FeedShell>{children}</FeedShell>;
}
