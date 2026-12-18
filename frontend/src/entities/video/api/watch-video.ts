"use client";

import { queryOptions, useQuery } from "@tanstack/react-query";

import { api } from "@/shared/api/http";
import { useObjectUrl } from "@/shared/lib/object-url";

import type { VideoResponse } from "../model/video-response";

export const watchVideoOptions = (id: string, viewerId: string | null) =>
  queryOptions({
    queryKey: ["watch", viewerId, id],
    queryFn: async ({ signal }) =>
      (await api.get<VideoResponse>(`/api/videos/${encodeURIComponent(id)}`, { signal })).data,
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
