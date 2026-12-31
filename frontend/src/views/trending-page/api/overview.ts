import { nextCursor } from "@/shared/lib/pagination";
import { infiniteQueryOptions, queryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";

import type { TrendingPeriod, TrendingType } from "@/shared/config/navigation/trending";

import type { TrendingOverview, TrendingRankPage } from "../model/overview";

export const trendingOverviewOptions = (period: TrendingPeriod) =>
  queryOptions({
    queryKey: ["trending-overview", period],
    queryFn: async ({ signal }) =>
      (await api.get<TrendingOverview>("/api/trending", { params: { period }, signal, skipAuthRefresh: true })).data,
    staleTime: 60_000,
    retry: false,
  });

export const trendingRankOptions = (type: TrendingType, period: TrendingPeriod) =>
  infiniteQueryOptions({
    queryKey: ["trending-rank", type, period],
    initialPageParam: null as string | null,
    queryFn: async ({ pageParam, signal }) =>
      (await api.get<TrendingRankPage>(`/api/trending/${type}`, {
        params: { period, cursor: pageParam ?? undefined },
        signal,
        skipAuthRefresh: true,
      })).data,
    getNextPageParam: (page, _pages, _last, used) => nextCursor(page, used),
    staleTime: 60_000,
    retry: false,
  });
