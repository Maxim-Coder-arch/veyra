import { queryOptions } from "@tanstack/react-query";

import type { VideoContentType } from "@/entities/video";
import { api } from "@/shared/api/http";

import type { AnalyticsPeriod } from "./analytics";

export interface AnalyticsRange {
  from: string;
  until: string;
  previousFrom: string | null;
  previousUntil: string | null;
}

type PeriodPoint<T> = AnalyticsRange & { current: T | null; previous: T | null };

export interface SubscriptionCounts {
  subscriptions: number;
  unsubscriptions: number;
  net: number;
}

export interface AudienceAnalytics extends PeriodPoint<SubscriptionCounts> {
  historyFrom: string | null;
  subscriberCount: number;
  points: PeriodPoint<SubscriptionCounts>[];
}

export interface ReachCounts {
  impressions: number;
  clicks: number;
  clickThroughRate: number | null;
}

export interface ReachAnalytics extends PeriodPoint<ReachCounts> {
  historyFrom: string | null;
}

export interface PublicationMetrics {
  views: number;
  watchSeconds: number;
  averageWatchSeconds: number | null;
  likes: number;
  dislikes: number;
  comments: number;
}

export interface PublicationAnalytics {
  id: string;
  title: string;
  thumbnailUrl: string | null;
  publishedAt: string;
  contentType: VideoContentType;
  metrics: PublicationMetrics;
}

export interface ContentAnalytics extends AnalyticsRange {
  formats: { contentType: VideoContentType; current: PublicationMetrics; previous: PublicationMetrics | null }[];
  items: PublicationAnalytics[];
  page: number;
  totalPages: number;
  totalCount: number;
}

export interface PublicationDetail {
  publication: PublicationAnalytics;
  previous: PublicationMetrics | null;
  points: PeriodPoint<Pick<PublicationMetrics, "views" | "watchSeconds">>[];
}

export type ContentAnalyticsSort = "views" | "watch" | "likes" | "comments" | "recent";
export interface ContentAnalyticsFilters {
  contentType?: VideoContentType;
  sort: ContentAnalyticsSort;
  page: number;
}

const root = "/api/studio/analytics";

export const audienceAnalyticsOptions = (userId: string, period: AnalyticsPeriod) => queryOptions({
  queryKey: ["studio", userId, "analytics-audience", period],
  queryFn: async ({ signal }) => (await api.get<AudienceAnalytics>(`${root}/audience`, { params: { period }, signal })).data,
  enabled: Boolean(userId),
});

export const reachAnalyticsOptions = (userId: string, period: AnalyticsPeriod) => queryOptions({
  queryKey: ["studio", userId, "analytics-reach", period],
  queryFn: async ({ signal }) => (await api.get<ReachAnalytics>(`${root}/reach`, { params: { period }, signal })).data,
  enabled: Boolean(userId),
});

export const contentAnalyticsOptions = (userId: string, period: AnalyticsPeriod, filters: ContentAnalyticsFilters) => queryOptions({
  queryKey: ["studio", userId, "analytics-content", period, filters],
  queryFn: async ({ signal }) =>
    (await api.get<ContentAnalytics>(`${root}/content`, { params: { period, ...filters, limit: 12 }, signal })).data,
  enabled: Boolean(userId),
});

export const publicationAnalyticsOptions = (userId: string, period: AnalyticsPeriod, videoId: string) => queryOptions({
  queryKey: ["studio", userId, "analytics-publication", period, videoId],
  queryFn: async ({ signal }) =>
    (await api.get<PublicationDetail>(`${root}/content/${encodeURIComponent(videoId)}`, { params: { period }, signal })).data,
  enabled: Boolean(userId && videoId),
});
