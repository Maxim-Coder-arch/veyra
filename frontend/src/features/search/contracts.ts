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
}

interface Section<T> {
  total: number;
  items: T[];
}

export interface SearchResponse {
  total: number;
  videos: Section<VideoCardDto>;
  shorts: Section<VideoCardDto>;
  channels: Section<SearchChannel>;
  categories: Section<Category>;
}

export interface HistoryItem {
  id: string;
  query: string;
  lastUsedAt: string;
}

export interface Suggestion {
  query: string;
  source: "history" | "popular";
  historyId?: string | null;
}
