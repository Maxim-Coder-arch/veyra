import type { TrendingTopic, TrendingTopicFilter } from "@/entities/video";

export type TrendingFormat = "all" | "video" | "short";

export type TrendingSort = "views" | "title" | "author";

export interface TrendingToolbarProps {
  topics: readonly TrendingTopic[];
  topic: TrendingTopicFilter;
  format: TrendingFormat;
  sort: TrendingSort;
  onTopicChange: (topic: TrendingTopicFilter) => void;
  onFormatChange: (format: TrendingFormat) => void;
  onSortChange: (sort: TrendingSort) => void;
}
