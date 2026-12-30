import { contentTypes, type SearchType } from "./contracts";
import { defaults, restorePreferences, type Preferences } from "./preferences";

export const sorts = {
  relevance: "По релевантности",
  date: "По дате публикации",
  views: "По количеству просмотров",
  popularity: "По популярности",
};

export type SearchSort = keyof typeof sorts;
export type SearchParameters = Omit<Preferences, "mode" | "types"> & {
  types?: SearchType[];
  sort: SearchSort;
};

export function effective(settings: Preferences, sort: SearchSort = "relevance"): SearchParameters {
  const { scope, period, duration } = settings.mode === "auto" ? defaults : settings;
  const types = settings.mode === "custom" ? contentTypes.filter(t => settings.types.includes(t)) : undefined;
  const media = !types || types.includes("Video") || types.includes("Short");
  return { types, scope, period: media ? period : "all", duration: media ? duration : "all", sort };
}

export function readParameters(params: URLSearchParams): SearchParameters {
  const types = params.getAll("types");
  const values = restorePreferences({
    mode: "custom", types, scope: params.get("scope"),
    period: params.get("period"), duration: params.get("duration"),
  });
  const sort = params.get("sort");
  const filters = effective(values, sort && Object.hasOwn(sorts, sort) ? sort as SearchSort : "relevance");
  // An absent type list (including legacy types=auto) never inherits device preferences.
  if (!contentTypes.some(t => types.includes(t))) filters.types = undefined;
  return filters;
}

export function parameters(filters: SearchParameters, q?: string) {
  const params = new URLSearchParams(q === undefined ? undefined : { q });
  filters.types?.forEach(type => params.append("types", type));
  for (const field of ["scope", "period", "duration"] as const) {
    if (filters[field] !== "all") params.set(field, filters[field]);
  }
  if (filters.sort !== "relevance") params.set("sort", filters.sort);
  return params;
}
