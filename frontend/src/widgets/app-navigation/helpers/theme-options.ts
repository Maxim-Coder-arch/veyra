import { FeedTheme, feedThemes } from "@/shared/model/appearance";

export const themeOptions = (
  Object.keys(feedThemes) as FeedTheme[]
).map((theme) => { 
  return {
    value: theme,
    label: feedThemes[theme] 
  }
});