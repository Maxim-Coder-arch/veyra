import { StyleSheet } from "react-native";

import {
  colors,
  fontSize,
  fontFamily,
  letterSpacingEm,
  lineHeight,
  lineHeightRatio,
  sizes,
  spacing,
  tracking,
} from "@/shared/config/theme";

export const styles = StyleSheet.create({
  hero: {
    position: "relative",
    justifyContent: "flex-end",
    minHeight: sizes.heroMinHeight,
    overflow: "hidden",
    backgroundColor: colors.graphite950,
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
    paddingBottom: spacing[6],
    paddingTop: spacing[16],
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
});
