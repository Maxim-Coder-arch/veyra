export const feedThemes = {
  aurora: "Aurora",
  midnight: "Midnight",
  ocean: "Ocean",
  violet: "Violet",
  ember: "Ember",
} as const;

export type FeedTheme = keyof typeof feedThemes;

export const isFeedTheme = (value: string | null): value is FeedTheme =>
  value !== null && Object.hasOwn(feedThemes, value);
