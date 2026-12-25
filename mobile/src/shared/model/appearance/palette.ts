import { colors } from "@/shared/config/theme";

import type { FeedTheme } from "./themes";

export interface FeedPalette {
  accent: string;
  accentHover: string;
  background: string;
  navigation: string;
  decoration: readonly [string, string, string];
  ambient: string;
}

const graphite: FeedPalette = {
    accent: colors.lime500,
    accentHover: colors.lime400,
    background: colors.graphite950,
    navigation: colors.graphite900,
    decoration: [colors.graphite900, colors.graphite900, colors.graphite900],
    ambient: "transparent",
  };

export const feedPalettes: Record<FeedTheme, FeedPalette> = { dark: graphite, light: graphite };
