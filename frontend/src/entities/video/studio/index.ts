import { queryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";

export type VideoVisibility = "Public" | "Unlisted" | "Private";

export interface StudioVideo {
  id: string;
  title: string;
  description: string;
  videoUrl: string;
  thumbnailUrl: string | null;
  hasCustomThumbnail: boolean;
  visibility: VideoVisibility;
  authorId: string;
  categoryId: string;
  viewsCount: number;
  createdAt: string;
}

export type VideoFields = Pick<StudioVideo, "title" | "description" | "categoryId" | "visibility">;
export type VideoOrder = "date_desc" | "date_asc";

export interface VideoFilters {
  page: number;
  pageSize: number;
  sort: VideoOrder;
  categoryId?: string;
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

export const studioVideosOptions = (userId: string, filters: VideoFilters) =>
  queryOptions({
    queryKey: [...studioVideoKeys.lists(userId), filters],
    queryFn: async ({ signal }) =>
      (await api.get<StudioVideoPage>("/api/videos/my", { params: filters, signal })).data,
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
