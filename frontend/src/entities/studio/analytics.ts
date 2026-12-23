import { queryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";

export type AnalyticsPeriod = "7" | "28" | "90" | "365" | "all";
export type AnalyticsMetric = keyof MetricValues;

export interface MetricValues {
  views: number;
  watchSeconds: number;
  subscribers: number | null;
  comments: number;
}

export interface AnalyticsPoint {
  from: string;
  until: string;
  previousFrom: string | null;
  previousUntil: string | null;
  current: MetricValues;
  previous: MetricValues | null;
}

export interface StudioAnalytics extends AnalyticsPoint {
  subscriptionHistoryFrom: string | null;
  subscriberCount: number;
  points: AnalyticsPoint[];
}

export const studioAnalyticsOptions = (userId: string, period: AnalyticsPeriod) => queryOptions({
  queryKey: ["studio", userId, "analytics", period],
  queryFn: async ({ signal }) =>
    (await api.get<StudioAnalytics>("/api/studio/analytics", { params: { period }, signal })).data,
  enabled: Boolean(userId),
});
