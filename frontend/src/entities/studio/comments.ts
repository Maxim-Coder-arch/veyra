import { infiniteQueryOptions, queryOptions } from "@tanstack/react-query";

import type { CommentPage, VideoComment } from "@/entities/comment";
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
  parentCommentId: string | null;
  isDeleted: boolean;
  repliesCount: number;
  hasOwnerReply: boolean;
}

interface StudioCommentsPage {
  items: StudioComment[];
  focus: StudioComment | null;
  page: number;
  hasMore: boolean;
}

export interface StudioCommentFilters {
  search?: string;
  contentType?: VideoContentType;
  status?: "published" | "deleted";
  reply?: "all" | "answered" | "unanswered";
  sort?: "new" | "old";
}

const commentsPath = "/api/studio/comments";
const commentPath = (id: string) => `${commentsPath}/${encodeURIComponent(id)}`;

export const studioCommentKeys = {
  lists: (userId: string) => ["studio", userId, "comments"] as const,
  threads: (userId: string, videoId: string) => ["studio", userId, "comment-replies", videoId] as const,
};

export const studioCommentsOptions = (userId: string, page: number, limit: number, focus?: string, filters?: StudioCommentFilters) => queryOptions({
  queryKey: [...studioCommentKeys.lists(userId), page, limit, focus, filters],
  queryFn: async ({ signal }) =>
    (await api.get<StudioCommentsPage>(commentsPath, { params: { page, limit, focus, ...filters }, signal })).data,
  enabled: Boolean(userId),
});

export function studioRepliesOptions(userId: string, videoId: string, id: string) {
  return infiniteQueryOptions({
    queryKey: [...studioCommentKeys.threads(userId, videoId), id],
    initialPageParam: "",
    queryFn: async ({ signal, pageParam }) => (await api.get<CommentPage>(`${commentPath(id)}/replies`, {
      signal, params: { cursor: pageParam || undefined },
    })).data,
    getNextPageParam: (page) => page.hasMore ? page.nextCursor ?? undefined : undefined,
    enabled: Boolean(userId),
  });
}

export const replyToStudioComment = async (id: string, text: string) =>
  (await api.post<VideoComment>(`${commentPath(id)}/replies`, { text })).data;

export async function removeStudioComment(id: string) {
  await api.delete(commentPath(id));
}
