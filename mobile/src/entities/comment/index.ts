import { infiniteQueryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";

export interface VideoComment {
  id: string;
  videoId: string;
  parentCommentId: string | null;
  isDeleted: boolean;
  text: string;
  authorId: string;
  authorName: string;
  authorAvatarUrl: string | null;
  createdAt: string;
  repliesCount: number;
}

interface CommentPage {
  items: VideoComment[];
  nextCursor: string | null;
  hasMore: boolean;
  totalCount: number;
}

const commentsPath = (video: string, parent: string | null) => parent
  ? `/api/comments/${encodeURIComponent(parent)}/replies`
  : `/api/videos/${encodeURIComponent(video)}/comments`;

export const commentKey = (viewer: string | null, video: string) => ["watch-comments", viewer, video] as const;

export const commentOptions = (viewer: string | null, video: string, parent: string | null) => infiniteQueryOptions({
  queryKey: [...commentKey(viewer, video), parent],
  initialPageParam: "",
  queryFn: async ({ pageParam, signal }) => (await api.get<CommentPage>(commentsPath(video, parent), {
    signal, params: { cursor: pageParam || undefined, sort: parent ? undefined : "popular", limit: 12 },
  })).data,
  getNextPageParam: (page) => page.hasMore && page.nextCursor ? page.nextCursor : undefined,
});

export async function publishComment(video: string, parent: string | null, text: string) {
  return (await api.post<VideoComment>(commentsPath(video, parent), { text })).data;
}
