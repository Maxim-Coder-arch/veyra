"use client";

import { useQuery } from "@tanstack/react-query";

import { api } from "@/shared/api/http";
import { useObjectUrl } from "@/shared/lib/object-url";

import { studioVideoKeys } from ".";

export function useStudioThumbnail(userId: string, id: string, url: string | null) {
  const internalUrl = url?.startsWith("/api/") ? url : null;
  const query = useQuery({
    queryKey: [...studioVideoKeys.thumbnail(userId, id), internalUrl],
    queryFn: async ({ signal }) =>
      (await api.get<Blob>(internalUrl!, { responseType: "blob", signal })).data,
    enabled: Boolean(userId && internalUrl),
    staleTime: 30_000,
  });
  const image = useObjectUrl(internalUrl ? query.data : null);

  return { src: internalUrl ? image : url, failed: query.isError, retry: query.refetch };
}
