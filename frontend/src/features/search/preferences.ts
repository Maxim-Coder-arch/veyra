import { contentTypes, type SearchType } from "./contracts";

export const periods = {
  all: "За всё время", hour: "За последний час", day: "За последние 24 часа",
  week: "За последнюю неделю", month: "За последние 30 дней", year: "За последние 365 дней",
};
export const durations = {
  all: "Любая", short: "Менее 4 минут", medium: "От 4 до 20 минут", long: "Более 20 минут",
};
export const scopes = { all: "Везде", titles: "Только в названиях" };

export interface Preferences {
  mode: "auto" | "custom";
  types: SearchType[];
  scope: keyof typeof scopes;
  period: keyof typeof periods;
  duration: keyof typeof durations;
}

export const defaults: Preferences = {
  mode: "auto", types: [...contentTypes], scope: "all", period: "all", duration: "all",
};

export function restorePreferences(value: unknown): Preferences {
  if (!value || typeof value !== "object") return defaults;
  const data = value as Partial<Preferences>;
  const types = contentTypes.filter(type => Array.isArray(data.types) && data.types.includes(type));
  return {
    mode: data.mode === "custom" ? "custom" : "auto",
    types: types.length ? types : defaults.types,
    scope: data.scope && Object.hasOwn(scopes, data.scope) ? data.scope : "all",
    period: data.period && Object.hasOwn(periods, data.period) ? data.period : "all",
    duration: data.duration && Object.hasOwn(durations, data.duration) ? data.duration : "all",
  };
}
