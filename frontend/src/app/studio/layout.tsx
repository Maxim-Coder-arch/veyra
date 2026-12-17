import type { Metadata } from "next";
import type { ReactNode } from "react";

import { StudioShell } from "@/widgets/studio-shell";

export const metadata: Metadata = { title: "Studio" };

export default function Layout({ children }: { children: ReactNode }) {
  return <StudioShell>{children}</StudioShell>;
}
