import { queryOptions } from "@tanstack/react-query";
import { searchApi } from "./api";
import { contentTypes, type SearchType } from "./contracts";
import type { Preferences } from "./preferences";

export function resultTypes(settings: Preferences, routeTypes?: string | string[]) {
  if (routeTypes === "auto") return undefined;
  const requested = Array.isArray(routeTypes) ? routeTypes : [routeTypes];
  const selected = contentTypes.filter(type => requested.includes(type));
  if (selected.length) return selected;
  return settings.mode === "custom" ? settings.types : undefined;
}

export const resultOptions = (viewer: string, query: string, types?: SearchType[]) =>
  queryOptions({
    queryKey: ["search", "results", viewer, query, types] as const,
    queryFn: ({ signal }) => searchApi.execute(query, types, signal),
    // Each execution records activity, including successful searches with no hits.
    staleTime: Infinity,
    retry: false,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
  });
