import { infiniteQueryOptions, queryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";

import { nextFeedCursor, type FeedPage, type HomeFeedPage } from "../model/feed-page";
import type { VideoCardDto, VideoContentType } from "../model/public-video";
import { publicVideoKeys } from "./keys";

type FeedCursor = NonNullable<ReturnType<typeof nextFeedCursor>>;
const initialCursor: () => FeedCursor | null = () => null;

export const homeFeedOptions = (viewer: string | null, enabled: boolean) => infiniteQueryOptions({
  queryKey: publicVideoKeys.home(viewer),
  enabled,
  initialPageParam: initialCursor(),
  queryFn: async ({ pageParam, signal }) =>
    (await api.get<HomeFeedPage>("/api/feed/home", { params: pageParam ?? undefined, signal })).data,
  getNextPageParam: nextFeedCursor,
});

export const channelVideosOptions = (viewer: string | null, id: string, type: VideoContentType) => infiniteQueryOptions({
  queryKey: publicVideoKeys.channel(viewer, id, type),
  initialPageParam: initialCursor(),
  queryFn: async ({ pageParam, signal }) => (await api.get<FeedPage>("/api/videos", {
    params: { ...pageParam, channelId: id, contentType: type, source: "Channel", limit: 12 }, signal,
  })).data,
  getNextPageParam: nextFeedCursor,
});

interface TrendingChannel {
  id: string;
  name: string;
  avatarUrl: string | null;
  subscribersCount: number;
}

interface TrendingOverview {
  videos: { status: string; items: { video: VideoCardDto | null }[] };
  authors: { status: string; items: { channel: TrendingChannel | null }[] };
}

export const homeTrendingOptions = (enabled: boolean) => queryOptions({
  queryKey: publicVideoKeys.trending,
  enabled,
  queryFn: async ({ signal }) =>
    (await api.get<TrendingOverview>("/api/trending", { params: { period: "24h" }, signal, skipAuthRefresh: true })).data,
  staleTime: 60_000,
});
