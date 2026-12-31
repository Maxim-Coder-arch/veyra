import { nextPageNumber } from "@/shared/lib/pagination";
import { infiniteQueryOptions, queryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";

import type { VideoContentType } from "../model/video-card";
import type { VideoResponse } from "../model/video-response";

export type { VideoVisibility } from "../model/video-response";
export type StudioVideo = VideoResponse & {
  status?: "Uploading" | "Processing" | "Failed" | "Ready";
  publishedAt?: string | null;
};

export type VideoFields = Pick<StudioVideo, "title" | "description" | "categoryId" | "visibility">;
export type VideoOrder = "date_desc" | "date_asc" | "published_desc" | "published_asc" | "views_desc";
export type VideoListStatus = "processing" | "uploading" | "transcoding" | "failed" | "unpublished" | "published";

export interface VideoFilters {
  page: number;
  pageSize: number;
  sort: VideoOrder;
  categoryId?: string;
  status?: VideoListStatus;
  contentType?: VideoContentType;
  visibility?: StudioVideo["visibility"];
  search?: string;
}

export interface StudioVideoPage {
  items: StudioVideo[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export const studioVideoKeys = {
  lists: (userId: string) => ["studio", userId, "video-list"] as const,
  thumbnail: (userId: string, id: string) => ["studio", userId, "video-thumbnail", id] as const,
  detail: (userId: string, id: string) => ["studio", userId, "video", id] as const,
};

async function fetchStudioVideos(filters: VideoFilters, signal: AbortSignal) {
  return (await api.get<StudioVideoPage>("/api/videos/my", { params: filters, signal })).data;
}

export const studioPublicationsOptions = (userId: string) =>
  infiniteQueryOptions({
    queryKey: [...studioVideoKeys.lists(userId), "publications"],
    initialPageParam: 1,
    queryFn: ({ pageParam, signal }) => fetchStudioVideos({ page: pageParam, pageSize: 12, sort: "date_desc" }, signal),
    getNextPageParam: (page, _pages, requested) => nextPageNumber(page, requested),
  });

export const studioVideosOptions = (userId: string, filters: VideoFilters) =>
  queryOptions({
    queryKey: [...studioVideoKeys.lists(userId), filters],
    queryFn: ({ signal }) => fetchStudioVideos(filters, signal),
    enabled: Boolean(userId),
  });

export function studioVideoPath(id: string) {
  return `/api/videos/my/${encodeURIComponent(id)}`;
}

export const studioVideoOptions = (userId: string, id: string) =>
  queryOptions({
    queryKey: studioVideoKeys.detail(userId, id),
    queryFn: async ({ signal }) => (await api.get<StudioVideo>(studioVideoPath(id), { signal })).data,
    enabled: Boolean(userId),
  });

export { videoStatsOptions, videoStatsPath } from "./stats";
export type {
  VideoStats,
  VideoStatsInterval,
  VideoStatsIntervals,
  VideoStatsTotals,
} from "./stats";
