import { StyleSheet } from "react-native";

import {
  colors,
  fontSize,
  fontFamily,
  letterSpacingEm,
  lineHeight,
  lineHeightRatio,
  radius,
  sizes,
  spacing,
  tracking,
} from "@/shared/config/theme";

export const styles = StyleSheet.create({
  hero: {
    position: "relative",
    minHeight: sizes.heroMinHeight,
    overflow: "hidden",
    backgroundColor: colors.graphite800,
  },
  slide: {
    position: "relative",
    justifyContent: "flex-end",
    minHeight: sizes.heroMinHeight,
    overflow: "hidden",
  },
  image: {
    ...StyleSheet.absoluteFill,
    width: "100%",
    height: "100%",
  },
  overlay: {
    ...StyleSheet.absoluteFill,
  },
  content: {
    gap: spacing[3],
    paddingHorizontal: spacing[4],
    paddingTop: spacing[16],
    paddingBottom: spacing[16],
  },
  kicker: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[2],
  },
  kickerLine: {
    width: spacing[4],
    height: sizes.borderThin,
  },
  kickerText: {
    fontSize: fontSize["2xs"],
    fontFamily: fontFamily.bold,
    lineHeight: lineHeight(fontSize["2xs"], lineHeightRatio.snug),
    letterSpacing: tracking(fontSize["2xs"], letterSpacingEm.widest),
    textTransform: "uppercase",
  },
  title: {
    color: colors.textPrimary,
    fontSize: fontSize["4xl"],
    fontFamily: fontFamily.extrabold,
    lineHeight: lineHeight(fontSize["4xl"], lineHeightRatio.none),
    letterSpacing: tracking(fontSize["4xl"], letterSpacingEm.tighter),
  },
  description: {
    color: colors.whiteMuted,
    fontSize: fontSize.sm,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
  watch: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "center",
    alignSelf: "flex-start",
    gap: spacing[2],
    minHeight: sizes.buttonLg,
    paddingHorizontal: spacing[5],
    borderRadius: radius.pill,
  },
  watchText: {
    fontSize: fontSize.sm,
    fontFamily: fontFamily.bold,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.none),
  },
  controls: {
    position: "absolute",
    left: spacing[4],
    right: spacing[4],
    bottom: spacing[4],
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    gap: spacing[2],
  },
  arrow: {
    alignItems: "center",
    justifyContent: "center",
    width: sizes.buttonMd,
    height: sizes.buttonMd,
    borderWidth: sizes.borderThin,
    borderColor: colors.glassBorder,
    borderRadius: radius.pill,
    backgroundColor: colors.glassDark50,
  },
  indicators: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[1],
  },
  indicator: {
    alignItems: "center",
    justifyContent: "center",
    width: spacing[7],
    height: sizes.buttonSm,
  },
  indicatorDot: {
    width: spacing[2],
    height: spacing[1],
    borderRadius: radius.pill,
  },
  indicatorDotActive: {
    width: spacing[4],
  },
});
