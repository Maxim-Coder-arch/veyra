import type { Creator } from "@/entities/creator";

export interface CreatorCardProps {
  creator: Creator;
}

export interface CreatorShowcaseProps {
  creators: readonly Creator[];
}
