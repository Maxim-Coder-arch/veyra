"use client";

import { nextCursor } from "@/shared/lib/pagination";
import { infiniteQueryOptions, queryOptions, useQuery } from "@tanstack/react-query";

import { api } from "@/shared/api/http";
import { useObjectUrl } from "@/shared/lib/object-url";

import type { VideoCardDto } from "../model/video-card";
import type { WatchPageResponse } from "../model/watch-page";

export const watchVideoOptions = (id: string, viewerId: string | null) =>
  queryOptions({
    queryKey: ["watch", viewerId, id],
    queryFn: async ({ signal }) =>
      (await api.get<WatchPageResponse>(`/api/videos/${encodeURIComponent(id)}/watch`, { signal })).data,
    retry: false,
  });

export function useWatchPoster(url: string | null, viewerId: string | null) {
  const internalUrl = url?.startsWith("/api/") && !url.includes("\\") ? url : null;
  const image = useQuery({
    queryKey: ["watch-poster", viewerId, internalUrl],
    queryFn: async ({ signal }) =>
      (await api.get<Blob>(internalUrl!, { responseType: "blob", signal })).data,
    enabled: Boolean(internalUrl),
    retry: false,
  });
  const objectUrl = useObjectUrl(image.data);

  return internalUrl ? objectUrl : url;
}

interface RelatedVideosPage {
  items: VideoCardDto[];
  nextCursor: string | null;
  hasMore: boolean;
}

export const relatedVideosOptions = (id: string, viewerId: string | null) =>
  infiniteQueryOptions({
    queryKey: ["watch-related", viewerId, id],
    initialPageParam: "",
    queryFn: async ({ pageParam, signal }) =>
      (await api.get<RelatedVideosPage>(`/api/videos/${encodeURIComponent(id)}/related`, {
        params: { cursor: pageParam || undefined, limit: 6 },
        signal,
      })).data,
    getNextPageParam: (page, _pages, _last, used) => nextCursor(page, used),
    retry: false,
  });
