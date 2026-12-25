export const themes = {
  dark: "Тёмная",
  light: "Светлая",
} as const;

export type Theme = keyof typeof themes;

export const defaultTheme: Theme = "dark";

export function normalizeTheme(value: unknown): Theme {
  return value === "light" ? "light" : defaultTheme;
}

export function resolveTheme(guestTheme: Theme, accountTheme: unknown, signedIn: boolean): Theme {
  return signedIn ? normalizeTheme(accountTheme) : guestTheme;
}

export const themeOptions = (Object.keys(themes) as Theme[]).map((theme) => ({
  value: theme,
  label: themes[theme],
}));
