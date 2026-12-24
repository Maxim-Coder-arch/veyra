import type { TrendingVideo } from "@/entities/video";

export interface TrendingVideoGridProps {
  id: string;
  title: string;
  description?: string;
  videos: readonly TrendingVideo[];
}
