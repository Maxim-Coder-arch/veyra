import { queryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";

import type { TrendingOverview, TrendingPeriod } from "../model/overview";

export const trendingOverviewOptions = (period: TrendingPeriod) =>
  queryOptions({
    queryKey: ["trending-overview", period],
    queryFn: async ({ signal }) =>
      (await api.get<TrendingOverview>("/api/trending", { params: { period }, signal, skipAuthRefresh: true })).data,
    staleTime: 60_000,
    retry: false,
  });
