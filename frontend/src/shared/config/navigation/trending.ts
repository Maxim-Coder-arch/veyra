export const trendingSections = {
  videos: { label: "Видео", title: "Видео в тренде" },
  shorts: { label: "Shorts", title: "Shorts в тренде" },
  authors: { label: "Авторы", title: "Авторы на подъёме" },
  categories: { label: "Категории", title: "Растущие категории" },
} as const;

export type TrendingType = keyof typeof trendingSections;

export const trendingPeriods = [
  { value: "60m", label: "Сейчас" },
  { value: "24h", label: "За 24 часа" },
  { value: "7d", label: "За 7 дней" },
] as const;

export type TrendingPeriod = (typeof trendingPeriods)[number]["value"];

const defaultPeriod: TrendingPeriod = "24h";

export function isTrendingType(value: string): value is TrendingType {
  return Object.hasOwn(trendingSections, value);
}

export function readTrendingPeriod(value: string | null): TrendingPeriod {
  return trendingPeriods.find((period) => period.value === value)?.value ?? defaultPeriod;
}

export function trendingPath(type?: TrendingType, period: TrendingPeriod = defaultPeriod) {
  const path = type ? `/trending/${type}` : "/trending";
  return period === defaultPeriod ? path : `${path}?period=${period}`;
}

export function isTrendingPath(pathname: string) {
  return pathname === "/trending" || pathname.startsWith("/trending/");
}
