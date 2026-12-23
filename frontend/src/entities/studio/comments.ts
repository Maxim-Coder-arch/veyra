import { queryOptions } from "@tanstack/react-query";

import type { VideoContentType } from "@/entities/video";
import { api } from "@/shared/api/http";

export interface StudioComment {
  id: string;
  text: string;
  createdAt: string;
  authorId: string;
  authorName: string;
  authorAvatarUrl: string | null;
  videoId: string;
  videoTitle: string;
  contentType: VideoContentType;
}

interface StudioCommentsPage {
  items: StudioComment[];
  focus: StudioComment | null;
  page: number;
  hasMore: boolean;
}

export const studioCommentsOptions = (userId: string, page: number, limit: number, focus?: string) => queryOptions({
  queryKey: ["studio", userId, "comments", page, limit, focus],
  queryFn: async ({ signal }) =>
    (await api.get<StudioCommentsPage>("/api/studio/comments", { params: { page, limit, focus }, signal })).data,
  enabled: Boolean(userId),
});
