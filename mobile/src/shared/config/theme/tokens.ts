export const colors = {
  transparent: "transparent",
  black: "#000000",
  blackSoft: "#050505",
  blackLight: "#080808",

  graphite950: "#0A0A0A",
  graphite900: "#101010",
  graphite850: "#141414",
  graphite800: "#181818",
  graphite750: "#1C1C1C",
  graphite700: "#202020",
  graphite650: "#282828",
  graphite600: "#303030",
  graphite500: "#404040",
  graphite400: "#555555",
  graphite300: "#707070",

  gray300: "#B3B3B3",
  gray500: "#888888",
  gray600: "#666666",

  white: "#FFFFFF",
  whiteSoft: "#F7F7F7",
  whiteMuted: "#EDEDED",

  lime400: "#D6F36A",
  lime500: "#C5ED35",
  cyan300: "#91EAF1",
  cyan400: "#54D9E7",
  blue200: "#B4DCFF",
  violet200: "#E9D9FF",
  violet300: "#D2B5FF",
  orange300: "#FFC49D",
  orange400: "#FFA66D",
  emerald500: "#1ED760",

  textPrimary: "#FFFFFF",
  textSecondary: "#B3B3B3",
  textTertiary: "#858585",
  textMuted: "#666666",
  textDisabled: "#454545",
  textInverse: "#000000",

  border: "rgba(255, 255, 255, 0.08)",
  borderSubtle: "rgba(255, 255, 255, 0.04)",
  borderMedium: "rgba(255, 255, 255, 0.12)",
  borderStrong: "rgba(255, 255, 255, 0.20)",

  glassWhite04: "rgba(255, 255, 255, 0.04)",
  glassWhite06: "rgba(255, 255, 255, 0.06)",
  glassWhite08: "rgba(255, 255, 255, 0.08)",
  glassWhite10: "rgba(255, 255, 255, 0.10)",
  glassWhite12: "rgba(255, 255, 255, 0.12)",
  glassWhite16: "rgba(255, 255, 255, 0.16)",

  glassDark40: "rgba(0, 0, 0, 0.40)",
  glassDark50: "rgba(0, 0, 0, 0.50)",
  glassDark60: "rgba(0, 0, 0, 0.60)",
  glassDark70: "rgba(0, 0, 0, 0.70)",
  glassDark80: "rgba(0, 0, 0, 0.80)",

  glassBorder: "rgba(255, 255, 255, 0.12)",
  glassBorderSubtle: "rgba(255, 255, 255, 0.06)",
  glassBorderHighlight: "rgba(255, 255, 255, 0.24)",

  surface: "#121212",
  surfaceSecondary: "#181818",
  surfaceTertiary: "#202020",
  surfaceElevated: "#252525",
  surfaceOverlay: "rgba(15, 15, 15, 0.96)",

  cardBackground: "#101010",
  cardBackgroundHover: "#181818",
  cardBorder: "rgba(255, 255, 255, 0.08)",
  durationBackground: "rgba(0, 0, 0, 0.78)",

  error: "#F04452",
  errorBg: "rgba(240, 68, 82, 0.12)",
  success: "#30D887",
  successBg: "rgba(48, 216, 135, 0.12)",
} as const;

export const spacing = {
  0: 0,
  1: 4,
  2: 8,
  3: 12,
  4: 16,
  5: 20,
  6: 24,
  7: 28,
  8: 32,
  9: 36,
  10: 40,
  12: 48,
  14: 56,
  16: 64,
  18: 72,
  20: 80,
  24: 96,
  28: 112,
  32: 128,
} as const;

export const radius = {
  xs: 4,
  sm: 6,
  md: 8,
  lg: 12,
  xl: 16,
  "2xl": 20,
  "3xl": 24,
  "4xl": 32,
  pill: 999,
  circle: 999,
} as const;

export const fontSize = {
  "2xs": 10,
  xs: 12,
  sm: 14,
  md: 16,
  lg: 18,
  xl: 20,
  "2xl": 24,
  "3xl": 28,
  "4xl": 32,
  "5xl": 40,
  "6xl": 48,
  "7xl": 56,
  "8xl": 64,
} as const;

export const fontWeight = {
  regular: "400",
  medium: "500",
  semibold: "600",
  bold: "700",
  extrabold: "800",
} as const;

export const fontFamily = {
  regular: "Inter_400Regular",
  medium: "Inter_500Medium",
  semibold: "Inter_600SemiBold",
  bold: "Inter_700Bold",
  extrabold: "Inter_800ExtraBold",
} as const;

export const lineHeightRatio = {
  none: 1,
  tight: 1.15,
  snug: 1.3,
  normal: 1.5,
  relaxed: 1.65,
} as const;

export const letterSpacingEm = {
  tighter: -0.05,
  tight: -0.025,
  normal: 0,
  wide: 0.025,
  wider: 0.05,
  widest: 0.1,
} as const;

export const opacity = {
  0: 0,
  5: 0.05,
  10: 0.1,
  15: 0.15,
  20: 0.2,
  25: 0.25,
  30: 0.3,
  40: 0.4,
  50: 0.5,
  60: 0.6,
  70: 0.7,
  75: 0.75,
  80: 0.8,
  90: 0.9,
  100: 1,
} as const;

export const duration = {
  instant: 80,
  fast: 150,
  normal: 250,
  medium: 350,
  slow: 500,
  slower: 700,
  ambient: 1200,
} as const;

export const sizes = {
  buttonSm: 32,
  buttonMd: 40,
  buttonLg: 48,
  buttonXl: 56,
  inputSm: 36,
  inputMd: 44,
  inputLg: 52,
  avatarXs: 24,
  avatarSm: 32,
  avatarMd: 40,
  avatarLg: 48,
  avatarXl: 64,
  avatar2xl: 96,
  iconXs: 14,
  iconSm: 16,
  iconMd: 20,
  iconLg: 24,
  iconXl: 32,
  icon2xl: 40,
  headerHeight: 56,
  tabBarHeight: 64,
  pagePadding: 16,
  sectionGap: 32,
  videoCardWidth: 220,
  shortCardWidth: 140,
  heroMinHeight: 420,
  borderThin: 1,
  focusOutline: 2,
} as const;

export const shadows = {
  sm: {
    shadowColor: colors.black,
    shadowOpacity: 0.22,
    shadowRadius: 6,
    shadowOffset: { width: 0, height: 2 },
    elevation: 3,
  },
  md: {
    shadowColor: colors.black,
    shadowOpacity: 0.28,
    shadowRadius: 16,
    shadowOffset: { width: 0, height: 6 },
    elevation: 6,
  },
  lg: {
    shadowColor: colors.black,
    shadowOpacity: 0.35,
    shadowRadius: 24,
    shadowOffset: { width: 0, height: 12 },
    elevation: 10,
  },
} as const;

export const gradients = {
  overlayBottom: ["transparent", "rgba(0, 0, 0, 0.35)", "rgba(0, 0, 0, 0.9)"] as const,
  overlayTop: ["rgba(0, 0, 0, 0.65)", "transparent"] as const,
  overlayHorizontal: ["rgba(0, 0, 0, 0.8)", "transparent"] as const,
  glass: ["rgba(255, 255, 255, 0.12)", "rgba(255, 255, 255, 0.03)", "rgba(255, 255, 255, 0.06)"] as const,
} as const;

export function lineHeight(size: number, ratio: number) {
  return Math.round(size * ratio);
}

export function tracking(size: number, em: number) {
  return size * em;
}
