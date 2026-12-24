import { queryOptions } from "@tanstack/react-query";

import type { VideoContentType } from "@/entities/video";
import { studioVideoKeys, type VideoVisibility } from "@/entities/video/studio";
import { api } from "@/shared/api/http";

export const studioStatusFilters = ["processing", "failed", "unpublished"] as const;
export type StudioStatusFilter = (typeof studioStatusFilters)[number];
export type StudioVideoStatus = "Uploading" | "Processing" | "Failed" | "Ready";

export interface StudioPublication {
  id: string;
  title: string;
  thumbnailUrl: string | null;
  contentType: VideoContentType;
  publishedAt: string;
  visibility: VideoVisibility;
  viewsCount: number;
  commentsCount: number;
  likesCount: number;
}

interface ContentBucket {
  filter: StudioStatusFilter;
  count: number;
  items: { id: string; title: string; status: StudioVideoStatus }[];
}

interface StudioContentSummary {
  publications: StudioPublication[];
  buckets: ContentBucket[];
}

export const studioDashboardContentOptions = (userId: string) => queryOptions({
  queryKey: [...studioVideoKeys.lists(userId), "dashboard-content"],
  queryFn: async ({ signal }) =>
    (await api.get<StudioContentSummary>("/api/studio/content", { signal })).data,
  enabled: Boolean(userId),
});
