import type { AnalyticsPeriod } from "@/entities/studio/analytics";
import type { ContentAnalyticsFilters, ContentAnalyticsSort } from "@/entities/studio/analytics-workspace";

export type AnalyticsTab = "overview" | "content" | "audience";
export interface AnalyticsLocation extends ContentAnalyticsFilters {
  tab: AnalyticsTab;
  period: AnalyticsPeriod;
  video?: string;
}

export const ANALYTICS_PATH = "/studio/analytics";

export const analyticsTabs = [
  { value: "overview", label: "Обзор" },
  { value: "content", label: "Контент" },
  { value: "audience", label: "Аудитория" },
] as const satisfies readonly { value: AnalyticsTab; label: string }[];

export const analyticsSorts = [
  { value: "views", label: "По просмотрам" },
  { value: "watch", label: "По времени просмотра" },
  { value: "likes", label: "По лайкам" },
  { value: "comments", label: "По комментариям" },
  { value: "recent", label: "Последние публикации" },
] as const satisfies readonly { value: ContentAnalyticsSort; label: string }[];

export function readAnalyticsLocation(params: Pick<URLSearchParams, "get">): AnalyticsLocation {
  const tab = analyticsTabs.find(({ value }) => value === params.get("tab"))?.value ?? "overview";
  const period = params.get("period");
  const sort = analyticsSorts.find(({ value }) => value === params.get("sort"))?.value ?? "views";
  const type = params.get("contentType");
  const video = params.get("video");
  const page = Number(params.get("page"));
  return {
    tab,
    period: period === "7" || period === "90" || period === "365" || period === "all" ? period : "28",
    sort,
    contentType: type === "Video" || type === "Short" ? type : undefined,
    page: Number.isSafeInteger(page) && page > 0 && page <= 100_000 ? page : 1,
    video: tab === "content" && video && /^[\da-f]{8}(-[\da-f]{4}){3}-[\da-f]{12}$/i.test(video) ? video : undefined,
  };
}

export function analyticsHref(location: AnalyticsLocation) {
  const params = new URLSearchParams();
  if (location.tab !== "overview") params.set("tab", location.tab);
  if (location.period !== "28") params.set("period", location.period);
  if (location.sort !== "views") params.set("sort", location.sort);
  if (location.contentType) params.set("contentType", location.contentType);
  if (location.page > 1) params.set("page", String(location.page));
  if (location.tab === "content" && location.video) params.set("video", location.video);
  return params.size ? `${ANALYTICS_PATH}?${params}` : ANALYTICS_PATH;
}
