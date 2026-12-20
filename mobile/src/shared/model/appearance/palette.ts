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

export const feedPalettes: Record<FeedTheme, FeedPalette> = {
  graphite: {
    accent: colors.lime500,
    accentHover: colors.lime400,
    background: colors.graphite950,
    navigation: colors.graphite900,
    decoration: [colors.graphite900, colors.graphite900, colors.graphite900],
    ambient: "transparent",
  },
  aurora: {
    accent: colors.lime500,
    accentHover: colors.lime400,
    background: colors.graphite950,
    navigation: "rgba(0, 43, 29, 0.94)",
    decoration: ["#003D46", "#007A78", "#C5ED35"],
    ambient: "rgba(0, 175, 193, 0.10)",
  },
  midnight: {
    accent: colors.blue200,
    accentHover: colors.whiteSoft,
    background: colors.blackSoft,
    navigation: "rgba(10, 10, 10, 0.94)",
    decoration: ["#000000", "#101020", "#202030"],
    ambient: "rgba(10, 132, 255, 0.10)",
  },
  ocean: {
    accent: colors.cyan400,
    accentHover: colors.cyan300,
    background: colors.blackLight,
    navigation: "rgba(0, 27, 64, 0.94)",
    decoration: ["#001B40", "#0054A6", "#20C5D8"],
    ambient: "rgba(32, 197, 216, 0.10)",
  },
  violet: {
    accent: colors.violet300,
    accentHover: colors.violet200,
    background: colors.graphite950,
    navigation: "rgba(33, 16, 57, 0.94)",
    decoration: ["#211039", "#50228A", "#A56EFF"],
    ambient: "rgba(139, 92, 246, 0.12)",
  },
  ember: {
    accent: colors.orange400,
    accentHover: colors.orange300,
    background: colors.graphite900,
    navigation: "rgba(90, 16, 24, 0.94)",
    decoration: ["#3D1010", "#8C3D0C", "#FF8A3D"],
    ambient: "rgba(255, 138, 61, 0.10)",
  },
};
