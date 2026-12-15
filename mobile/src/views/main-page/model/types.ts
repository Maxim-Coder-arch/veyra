import type { Creator } from "@/entities/creator";
import type { FeaturedVideoData, FeedVideo } from "@/entities/video";

export interface MainPageProps {
  creators: readonly Creator[];
  featured: readonly FeaturedVideoData[];
  popular: readonly FeedVideo[];
  shorts: readonly FeedVideo[];
  discoveries: readonly FeedVideo[];
  artwork: string;
}
