import { infiniteQueryOptions, queryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";

import type { VideoCardDto, WatchPage } from "../model/public-video";
import { publicVideoKeys } from "./keys";

export const watchOptions = (viewer: string | null, id: string, enabled = true) => queryOptions({
  queryKey: publicVideoKeys.watch(viewer, id),
  enabled,
  queryFn: async ({ signal }) =>
    (await api.get<WatchPage>(`/api/videos/${encodeURIComponent(id)}/watch`, { signal })).data,
});

interface Availability {
  authorId: string;
  publishedAt: string | null;
  isReadyForPlayback: boolean;
}

export const availabilityOptions = (viewer: string | null, id: string, enabled: boolean) => queryOptions({
  queryKey: [...publicVideoKeys.watch(viewer, id), "availability"],
  enabled,
  queryFn: async ({ signal }) =>
    (await api.get<Availability>(`/api/videos/${encodeURIComponent(id)}`, { signal })).data,
});

interface RelatedPage {
  items: VideoCardDto[];
  nextCursor: string | null;
  hasMore: boolean;
}

export const relatedOptions = (viewer: string | null, id: string) => infiniteQueryOptions({
  queryKey: publicVideoKeys.related(viewer, id),
  initialPageParam: "",
  queryFn: async ({ pageParam, signal }) => (await api.get<RelatedPage>(`/api/videos/${encodeURIComponent(id)}/related`, {
    params: { cursor: pageParam || undefined, limit: 8 }, signal,
  })).data,
  getNextPageParam: (page) => page.hasMore && page.nextCursor ? page.nextCursor : undefined,
});

interface ReactionResponse {
  id: string;
  videoId: string;
  isLike: boolean;
  createdAt: string;
}

export async function writeVideoReaction(id: string, value: boolean, current: boolean | null) {
  // The watch DTO has no reaction ID. Upsert identifies the caller's row, unlike the public reaction list.
  const { data } = await api.post<ReactionResponse>("/api/VideoReaction", { videoId: id, isLike: value });
  if (current === value) await api.delete(`/api/VideoReaction/${encodeURIComponent(data.id)}`);
}
