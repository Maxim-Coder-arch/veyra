import type { Creator } from "@/entities/creator";

import type { TrendingTopic, TrendingVideo } from "@/entities/video";

export interface TrendingPageProps {
  creators: readonly Creator[];
  topics: readonly TrendingTopic[];
  videos: readonly TrendingVideo[];
}
