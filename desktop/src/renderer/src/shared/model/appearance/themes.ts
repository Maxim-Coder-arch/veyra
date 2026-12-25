export const feedThemes = {
  dark: "Тёмная",
  light: "Светлая",
} as const;

export type FeedTheme = keyof typeof feedThemes;

export const defaultTheme: FeedTheme = "dark";

export function normalizeTheme(value: unknown): FeedTheme {
  return value === "light" ? "light" : defaultTheme;
}

export function resolveTheme(guestTheme: FeedTheme, accountTheme: unknown, signedIn: boolean): FeedTheme {
  return signedIn ? normalizeTheme(accountTheme) : guestTheme;
}
