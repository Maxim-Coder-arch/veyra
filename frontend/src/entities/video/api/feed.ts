import { infiniteQueryOptions, queryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";

import type { FeedCursor, HomeFeedPage, VideoContentType, VideoFeedPage, VideoFeedParams } from "../model/video-card";

export async function fetchVideoFeed(
  params: VideoFeedParams = {},
  signal?: AbortSignal,
): Promise<VideoFeedPage> {
  const { data } = await api.get<VideoFeedPage>("/api/videos", {
    params: {
      limit: params.limit,
      cursor: params.cursor ?? undefined,
      feedSessionId: params.feedSessionId ?? undefined,
      source: params.source,
      contentType: params.contentType,
      channelId: params.channelId,
      categoryId: params.categoryId,
    },
    signal,
  });

  return data;
}

export const videoFeedOptions = (params: VideoFeedParams, viewerId: string | null) =>
  queryOptions({
    queryKey: [
      "video-feed",
      viewerId,
      params.limit ?? null,
      params.cursor ?? null,
      params.feedSessionId ?? null,
      params.source ?? null,
      params.contentType ?? null,
      params.channelId ?? null,
      params.categoryId ?? null,
    ],
    queryFn: ({ signal }) => fetchVideoFeed(params, signal),
    retry: false,
  });

async function fetchHomeFeed(
  cursor: FeedCursor | null,
  categoryId: string | null,
  signal: AbortSignal,
): Promise<HomeFeedPage> {
  const { data } = await api.get<HomeFeedPage>("/api/feed/home", {
    params: { ...cursor, categoryId: categoryId ?? undefined },
    signal,
  });

  return data;
}

function initialFeedCursor(): FeedCursor | null {
  return null;
}

export const homeFeedOptions = (viewerId: string | null, categoryId: string | null = null) =>
  infiniteQueryOptions({
    queryKey: ["home-feed", viewerId, categoryId],
    initialPageParam: initialFeedCursor(),
    queryFn: ({ pageParam, signal }) => fetchHomeFeed(pageParam, categoryId, signal),
    getNextPageParam: (lastPage): FeedCursor | undefined =>
      lastPage.hasMore && lastPage.nextCursor
        ? { cursor: lastPage.nextCursor, feedSessionId: lastPage.feedSessionId }
        : undefined,
    staleTime: Infinity,
    retry: false,
  });

export const shortsFeedOptions = (viewerId: string | null) =>
  infiniteQueryOptions({
    queryKey: ["shorts-feed", viewerId],
    initialPageParam: initialFeedCursor(),
    queryFn: ({ pageParam, signal }) =>
      fetchVideoFeed({ ...pageParam, contentType: "Short", limit: 8 }, signal),
    getNextPageParam: (lastPage): FeedCursor | undefined =>
      lastPage.hasMore && lastPage.nextCursor
        ? { cursor: lastPage.nextCursor, feedSessionId: lastPage.feedSessionId }
        : undefined,
    staleTime: Infinity,
    retry: false,
  });

export const channelVideosOptions = (channelId: string, viewerId: string | null, contentType: VideoContentType) =>
  infiniteQueryOptions({
    queryKey: ["channel-videos", viewerId, channelId, contentType],
    initialPageParam: initialFeedCursor(),
    queryFn: ({ pageParam, signal }) =>
      fetchVideoFeed({ ...pageParam, channelId, contentType, source: "Channel", limit: 12 }, signal),
    getNextPageParam: (lastPage): FeedCursor | undefined =>
      lastPage.hasMore && lastPage.nextCursor
        ? { cursor: lastPage.nextCursor, feedSessionId: lastPage.feedSessionId }
        : undefined,
    staleTime: 30_000,
    retry: false,
  });

export const categoryVideosOptions = (categoryId: string, viewerId: string | null) =>
  infiniteQueryOptions({
    queryKey: ["category-videos", viewerId, categoryId],
    initialPageParam: initialFeedCursor(),
    queryFn: ({ pageParam, signal }) =>
      fetchVideoFeed({ ...pageParam, categoryId, source: "Search", contentType: "Video" }, signal),
    getNextPageParam: (lastPage): FeedCursor | undefined =>
      lastPage.hasMore && lastPage.nextCursor
        ? { cursor: lastPage.nextCursor, feedSessionId: lastPage.feedSessionId }
        : undefined,
    retry: false,
  });
