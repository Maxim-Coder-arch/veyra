import { type FeedTheme, feedThemes } from "@/shared/model/appearance";

export const themeOptions = (Object.keys(feedThemes) as FeedTheme[]).map(
  (theme) => ({
    value: theme,
    label: feedThemes[theme],
  }),
);
