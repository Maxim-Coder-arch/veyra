import type { PropsWithChildren, RefObject } from "react";

export type HorizontalSectionVariant = "video" | "short" | "creator";

export interface ScrollEdges {
  start: boolean;
  end: boolean;
}

export interface HorizontalSectionProps extends PropsWithChildren {
  id: string;
  title: string;
  description?: string;
  variant?: HorizontalSectionVariant;
}

export interface SectionHeadingProps {
  id: string;
  title: string;
  description?: string;
  edges: ScrollEdges;
  onScrollPrevious: () => void;
  onScrollNext: () => void;
}

export interface SectionScrollControlsProps {
  id: string;
  title: string;
  edges: ScrollEdges;
  onScrollPrevious: () => void;
  onScrollNext: () => void;
}

export interface SectionListProps extends PropsWithChildren {
  id: string;
  variant: HorizontalSectionVariant;
  listRef: RefObject<HTMLUListElement | null>;
}