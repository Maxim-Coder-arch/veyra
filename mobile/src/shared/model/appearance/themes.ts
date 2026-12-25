export const feedThemes = {
  dark: "Тёмная",
  light: "Светлая",
} as const;

export type FeedTheme = keyof typeof feedThemes;

export const defaultTheme: FeedTheme = "dark";

export function normalizeTheme(value: unknown): FeedTheme {
  return value === "light" ? "light" : defaultTheme;
}

export function readStoredTheme(state: unknown): FeedTheme {
  return normalizeTheme(state && typeof state === "object" && "theme" in state ? state.theme : undefined);
}
