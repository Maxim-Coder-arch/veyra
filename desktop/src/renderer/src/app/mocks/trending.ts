import type { Creator } from "@/entities/creator";
import type {
  FeedVideo,
  TrendingTopic,
  TrendingTopicId,
  TrendingVideo,
} from "@/entities/video";

import { getAllVideos, mockFeed } from "./feed";

export const trendingTopics: readonly TrendingTopic[] = [
  { id: "all", label: "Все темы" },
  { id: "travel", label: "Путешествия" },
  { id: "city", label: "Города" },
  { id: "nature", label: "Природа" },
  { id: "afterglow", label: "После заката" },
];

interface TrendingVideoMeta {
  topic: TrendingTopicId;
  viewsCount: number;
  views?: string;
}

const meta: Record<string, TrendingVideoMeta> = {
  roads: { topic: "travel", viewsCount: 112000 },
  golden: { topic: "afterglow", viewsCount: 87000 },
  city: { topic: "city", viewsCount: 76000 },
  forest: { topic: "nature", viewsCount: 64000 },
  "blue-hour": { topic: "nature", viewsCount: 84000 },
  desert: { topic: "travel", viewsCount: 42000 },
  "open-sea": { topic: "nature", viewsCount: 38000 },
  horizon: { topic: "afterglow", viewsCount: 29000 },
  "above-the-clouds": { topic: "travel", viewsCount: 128000 },
  "after-dark": { topic: "city", viewsCount: 96000 },
  rain: { topic: "city", viewsCount: 54000, views: "54 тыс. просмотров" },
  snow: { topic: "nature", viewsCount: 47000, views: "47 тыс. просмотров" },
  wild: { topic: "travel", viewsCount: 39000, views: "39 тыс. просмотров" },
  steps: { topic: "travel", viewsCount: 31000, views: "31 тыс. просмотров" },
  lighthouse: { topic: "travel", viewsCount: 27000, views: "27 тыс. просмотров" },
  tide: { topic: "nature", viewsCount: 23000, views: "23 тыс. просмотров" },
  berries: { topic: "nature", viewsCount: 19000, views: "19 тыс. просмотров" },
};

const creators = new Map<string, Creator>(
  mockFeed.creators.map((creator) => [creator.id, creator]),
);

const toTrendingVideo = (video: FeedVideo): TrendingVideo | null => {
  const info = meta[video.id];
  const creator = creators.get(video.author.id);

  if (!info || !creator) return null;

  return {
    ...video,
    topic: info.topic,
    viewsCount: info.viewsCount,
    views: video.views ?? info.views,
    author: {
      ...video.author,
      avatar: creator.avatar,
    },
  };
};

export const trendingVideos: readonly TrendingVideo[] = getAllVideos()
  .map(toTrendingVideo)
  .filter((video): video is TrendingVideo => video !== null);
