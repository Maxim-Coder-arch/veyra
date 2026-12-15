import type { PropsWithChildren } from "react";

export type HorizontalSectionVariant = "video" | "short" | "creator";

export interface HorizontalSectionProps extends PropsWithChildren {
  id: string;
  title: string;
  description?: string;
  variant?: HorizontalSectionVariant;
}
