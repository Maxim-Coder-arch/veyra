import { nextPageNumber } from "@/shared/lib/pagination";
import { infiniteQueryOptions } from "@tanstack/react-query";

import type { VideoCardDto } from "@/entities/video";
import { api } from "@/shared/api/http";

import type { ChannelInfo } from "..";

export type ChannelPublication = Pick<VideoCardDto,
  "videoId" | "contentType" | "title" | "thumbnailUrl" | "publishedAt" | "viewsCount" | "durationSeconds"
>;

export type CatalogChannel = Omit<ChannelInfo, "userId"> & {
  subscribersCount: number;
  publications: ChannelPublication[];
};

interface ChannelCatalogPage {
  items: CatalogChannel[];
  page: number;
  totalPages: number;
}

export const channelCatalogOptions = (search: string) =>
  infiniteQueryOptions({
    queryKey: ["channel-catalog", search],
    initialPageParam: 1,
    queryFn: async ({ pageParam, signal }) =>
      (await api.get<ChannelCatalogPage>("/api/channel/catalog", {
        params: { page: pageParam, search: search || undefined },
        signal,
      })).data,
    getNextPageParam: (page, _pages, requested) => nextPageNumber(page, requested),
    staleTime: 30_000,
  });
