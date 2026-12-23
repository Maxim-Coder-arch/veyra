import { infiniteQueryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";

export type CommentSort = "popular" | "new" | "old";

export interface VideoComment {
  id: string;
  videoId: string;
  parentCommentId: string | null;
  depth: number;
  text: string;
  isDeleted: boolean;
  authorId: string;
  authorName: string;
  authorChannelId: string | null;
  authorChannelName: string;
  authorAvatarUrl: string | null;
  isVideoAuthor: boolean;
  createdAt: string;
  updatedAt: string | null;
  repliesCount: number;
  likesCount: number;
  dislikesCount: number;
  currentUserReaction: boolean | null;
}

export interface CommentPage {
  items: VideoComment[];
  nextCursor: string | null;
  hasMore: boolean;
  totalCount: number;
}

const rootsPath = (videoId: string) => `/api/videos/${encodeURIComponent(videoId)}/comments`;
const commentPath = (id: string) => `/api/comments/${encodeURIComponent(id)}`;
const repliesPath = (id: string) => `${commentPath(id)}/replies`;

export const commentKeys = {
  video: (videoId: string, viewerId: string | null) => ["watch-comments", viewerId, videoId] as const,
};

export function commentsOptions(videoId: string, viewerId: string | null, parentId: string | null, sort: CommentSort) {
  return infiniteQueryOptions({
    queryKey: [...commentKeys.video(videoId, viewerId), parentId, parentId ? null : sort],
    initialPageParam: "",
    queryFn: async ({ signal, pageParam }) =>
      (await api.get<CommentPage>(parentId ? repliesPath(parentId) : rootsPath(videoId), {
        signal,
        params: { cursor: pageParam || undefined, sort: parentId ? undefined : sort },
      })).data,
    getNextPageParam: (page) => page.hasMore ? page.nextCursor ?? undefined : undefined,
    retry: false,
  });
}

export const createComment = async (videoId: string, parentId: string | null, text: string) =>
  (await api.post<VideoComment>(parentId ? repliesPath(parentId) : rootsPath(videoId), { text })).data;

export const editComment = async (id: string, text: string) =>
  (await api.put<VideoComment>(commentPath(id), { text })).data;

export const deleteComment = async (id: string) => { await api.delete(commentPath(id)); };

export async function setCommentReaction(id: string, isLike: boolean | null) {
  const path = `${commentPath(id)}/reaction`;
  if (isLike === null) await api.delete(path);
  else await api.put(path, { isLike });
}
