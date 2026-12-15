import type { FeedTheme } from "@/shared/model/appearance";

import type { destinations } from "./destinations.data";

export interface NavigationItemProps {
  destination: (typeof destinations)[number];
  active: boolean;
  onPress: () => void;
}

export interface NavigationThemeProps {
  theme: FeedTheme;
  onThemeChange: (theme: FeedTheme) => void;
}
