import type { Category } from "@/entities/category";
import type { VideoCardDto } from "@/entities/video";

export const contentTypes = ["Video", "Short", "Channel", "Category"] as const;
export type SearchType = typeof contentTypes[number];

export interface SearchChannel {
  id: string;
  name: string;
  slug: string;
  description: string | null;
  avatarUrl: string | null;
  subscribersCount: number;
  bannerUrl?: string | null;
  publications?: VideoCardDto[];
}

interface Section<T> {
  hasMore?: boolean;
  total: number;
  items: T[];
}

export interface SearchResponse {
  nextCursor?: string | null;
  total: number;
  videos: Section<VideoCardDto>;
  shorts: Section<VideoCardDto>;
  channels: Section<SearchChannel>;
  categories: Section<Category & { videos?: VideoCardDto[] }>;
}

export interface HistoryItem {
  id: string;
  query: string;
  lastUsedAt: string;
}

export interface Suggestion {
  query: string;
  source: "history" | "popular" | "title";
  historyId?: string | null;
}
