import { infiniteQueryOptions, queryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";

import type { HomeFeedCursor, HomeFeedPage, VideoFeedPage, VideoFeedParams } from "../model/video-card";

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
    ],
    queryFn: ({ signal }) => fetchVideoFeed(params, signal),
    retry: false,
  });

async function fetchHomeFeed(cursor: HomeFeedCursor | null, signal: AbortSignal): Promise<HomeFeedPage> {
  const { data } = await api.get<HomeFeedPage>("/api/feed/home", {
    params: cursor ?? undefined,
    signal,
  });

  return data;
}

function initialHomeCursor(): HomeFeedCursor | null {
  return null;
}

export const homeFeedOptions = (viewerId: string | null) =>
  infiniteQueryOptions({
    queryKey: ["home-feed", viewerId],
    initialPageParam: initialHomeCursor(),
    queryFn: ({ pageParam, signal }) => fetchHomeFeed(pageParam, signal),
    getNextPageParam: (lastPage): HomeFeedCursor | undefined =>
      lastPage.hasMore && lastPage.nextCursor
        ? { cursor: lastPage.nextCursor, feedSessionId: lastPage.feedSessionId }
        : undefined,
    staleTime: Infinity,
    retry: false,
  });
