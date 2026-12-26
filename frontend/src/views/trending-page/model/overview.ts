import type { VideoCardDto } from "@/entities/video";

import type { TrendingPeriod, TrendingType } from "@/shared/config/navigation/trending";

export interface TrendingChannel {
  id: string;
  name: string;
  slug: string;
  avatarUrl: string | null;
  bannerUrl: string | null;
  subscribersCount: number;
  latestVideo: VideoCardDto | null;
}

export interface TrendingCategory {
  id: string;
  name: string;
  videos: VideoCardDto[];
}

export interface TrendingItem {
  entityId: string;
  currentViews: number;
  previousViews: number;
  netSubscribers: number | null;
  video: VideoCardDto | null;
  channel: TrendingChannel | null;
  category: TrendingCategory | null;
}

export interface TrendingSection {
  status: "warming_up" | "ready";
  items: TrendingItem[];
}

export interface TrendingOverview {
  period: TrendingPeriod;
  videos: TrendingSection;
  shorts: TrendingSection;
  authors: TrendingSection;
  categories: TrendingSection;
}


export interface TrendingRankPage extends TrendingSection {
  period: TrendingPeriod;
  type: TrendingType;
  nextCursor: string | null;
  hasMore: boolean;
}
