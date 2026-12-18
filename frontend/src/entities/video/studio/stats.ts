import { queryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";

export interface VideoStatsTotals {
  viewsCount: number;
  uniqueViewersCount: number;
  likesCount: number;
  dislikesCount: number;
  commentsCount: number;
  impressionsCount: number;
  averageWatchDuration: number;
  completionRate: number;
  updatedAt: string | null;
}

export interface VideoStatsInterval {
  viewsCount: number;
  uniqueViewersCount: number;
  impressionsCount: number;
  averageWatchDuration: number;
  completionRate: number;
}

export interface VideoStatsIntervals {
  hour: VideoStatsInterval;
  day: VideoStatsInterval;
  week: VideoStatsInterval;
  month: VideoStatsInterval;
}

export interface VideoStats {
  videoId: string;
  total: VideoStatsTotals;
  intervals: VideoStatsIntervals;
}

export function videoStatsPath(videoId: string) {
  return `/api/videos/${encodeURIComponent(videoId)}/stats`;
}

export const videoStatsOptions = (userId: string, videoId: string) =>
  queryOptions({
    queryKey: ["video-stats", userId, videoId],
    queryFn: async ({ signal }) => (await api.get<VideoStats>(videoStatsPath(videoId), { signal })).data,
    enabled: Boolean(userId),
  });
